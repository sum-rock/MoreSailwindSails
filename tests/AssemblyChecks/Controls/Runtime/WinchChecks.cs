using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.Controls.Runtime;

// Checks winch ownership and controller lifetime contracts without running Unity.
internal static class WinchChecks
{
    internal static void Run(Assembly assembly)
    {
        const BindingFlags all =
            BindingFlags.Public
            | BindingFlags.NonPublic
            | BindingFlags.Static
            | BindingFlags.Instance;
        var manager = assembly.GetType("MoreSailwindSails.Controls.WinchControls", true);
        var owned = assembly.GetType(
            "MoreSailwindSails.Controls.Runtime.OwnedWinch",
            throwOnError: true
        );
        var clone = assembly.GetType(
            "MoreSailwindSails.Controls.Runtime.WinchClone",
            throwOnError: true
        );
        var group = assembly.GetType(
            "MoreSailwindSails.Controls.Runtime.WinchGroup",
            throwOnError: true
        );
        var prepare = clone.GetMethod("Create", all);
        var calls = CalledMethods(prepare).ToArray();
        Check(
            calls.Any(m => m.Name == "ResetClonedOutline")
                && calls.Any(m => m.Name == "Instantiate")
                && calls.Any(m => m.Name == "SetActive"),
            "Inactive clone/outline initialization missing."
        );
        var position = CalledMethods(owned.GetMethod("Position", all)).ToArray();
        Check(
            owned.GetMethod("Position", all).GetParameters().Length == 1
                && position.Any(m => m.Name == "get_Source")
                && position.Count(m => m.Name == "get_lossyScale") == 2
                && position.Any(m => m.Name == "set_localScale"),
            "Clones must preserve donor world scale while compensating for their mount's scale."
        );
        Check(
            position.Any(m => m.Name == "SetPositionAndRotation")
                && !position.Any(m =>
                    m.Name is "set_localRotation" or "set_localEulerAngles" or "Rotate"
                ),
            "Placement overwrites wheel input rotation."
        );
        var suspend = Instructions(owned.GetMethod("Suspend", all)).ToArray();
        Check(
            suspend[0].Code == OpCodes.Ldarg_1
                && (suspend[1].Code == OpCodes.Brfalse_S || suspend[1].Code == OpCodes.Brfalse)
                && suspend.Any(i => i.Operand is MethodInfo m && m.Name == "Detach"),
            "Suspension must gate controller detachment on the preservation argument."
        );
        Check(
            CalledMethods(clone.GetMethod("Detach", all)).Any(m => m.Name == "SetParent"),
            "Controllers are not preserved outside destroyed mounts."
        );
        Check(
            !CalledMethods(clone.GetMethod("Destroy", all))
                .Any(m => m.Name is "Detach" or "SetParent"),
            "Final clone destruction must not reparent controllers into a dying boat."
        );
        var disposeCalls = CalledMethods(owned.GetMethod("Dispose", all)).ToArray();
        Check(
            disposeCalls.Any(m => m.Name == "Remove")
                && disposeCalls.Any(m => m.DeclaringType == clone && m.Name == "Destroy")
                && !disposeCalls.Any(m => m.Name is "Detach" or "Retire" or "SetParent"),
            "Disposal bypasses group claim cleanup."
        );
        CheckLastArgument(group.GetMethod("Remove", all), "SuspendRole", OpCodes.Ldc_I4_0, 1);
        CheckLastArgument(group.GetMethod("Suspend", all), "Release", OpCodes.Ldarg_1, 2);
        CheckLastArgument(group.GetMethod("Release", all), "Suspend", OpCodes.Ldarg_2, 1);
        CheckLastArgument(group.GetMethod("SuspendRole", all), "Release", OpCodes.Ldarg_2, 1);
        Check(
            !CalledMethods(group.GetMethod("SuspendRole", all)).Any(m => m.Name == "Suspend")
                && CalledMethods(group.GetMethod("Bind", all)).Any(m => m.Name == "Release"),
            "A broken binding must release only the affected sheet pair or halyard."
        );
        var retire = owned.GetMethod("Retire", all);
        CheckLastArgument(retire, "SuspendRole", OpCodes.Ldc_I4_1, 1);
        CheckOrderedCalls(retire, "SuspendRole", "Detach", "Dispose");
        foreach (string method in new[] { "Dispose", "Retire" })
        {
            var instructions = Instructions(owned.GetMethod(method, all)).ToArray();
            Check(
                instructions.Take(4).Any(i => i.Code == OpCodes.Ret)
                    && instructions
                        .Take(4)
                        .Any(i => i.Operand is FieldInfo f && f.Name == "disposed"),
                method + " no longer returns early for already disposed controls."
            );
        }
        var tick = manager.GetMethod("LateUpdate", all);
        var cleanupCalls = CalledMethods(tick).ToArray();
        CheckOrderedCalls(
            tick,
            "Begin",
            "CleanUp",
            "PrepareInventory",
            "UpdateRequest",
            "ReleaseUnused",
            "Allocate"
        );
        Check(
            cleanupCalls.Last().Name == "set_enabled" && cleanupCalls[^2].Name == "get_Pending",
            "A settled allocator must disable its Unity callback."
        );
        CheckOrderedCalls(manager.GetMethod("Wake", all), "Request", "set_enabled");
        foreach (
            var method in new[]
            {
                "RequestUpdate",
                "Register",
                "Unregister",
                "Create",
                "Configure",
                "InvalidateInventory",
            }
        )
            Check(
                CalledMethods(manager.GetMethod(method, all)).Any(m => m.Name == "Wake"),
                method + " must wake the boat's allocator."
            );
        var fitted = assembly.GetType("MoreSailwindSails.Controls.FittedStayControls", true);
        var ensure = group.GetMethod("Ensure", all);
        Check(
            CalledMethods(group.GetMethod("UpdateRequest", all))
                .Any(m => m.Name == "EnsureControls")
                && CalledMethods(group.GetMethod("EnsureControls", all))
                    .Count(m => m.Name == "Ensure") == 3
                && ensure.GetMethodBody().ExceptionHandlingClauses.Count > 0
                && CalledMethods(ensure).Any(m => m.DeclaringType == manager && m.Name == "Create")
                && !CalledMethods(ensure)
                    .Any(m => m.Name is "Suspend" or "Retire" or "Unregister" or "Register"),
            "Each missing donor must retry independently on the allocator schedule without retiring siblings."
        );
        Check(
            !CalledMethods(group.GetMethod("Remove", all))
                .Any(m => m.DeclaringType == manager && m.Name == "Remove")
                && CalledMethods(fitted.GetMethod("Attach", all))
                    .Any(m => m.Name == "HasMountConsumer"),
            "An empty control set must retain its owner and fitted sails must reuse mount-owned controls."
        );
        var invalidation = assembly.GetType(
            "MoreSailwindSails.Controls.Patches.WinchInventoryInvalidationPatch",
            true
        );
        var targets =
            (IEnumerable<MethodBase>)
                invalidation.GetMethod("TargetMethods", all).Invoke(null, null);
        Check(
            targets.Any(m =>
                m.DeclaringType.Name == "Mast" && m.Name == "UpdateControllerAttachments"
            )
                && targets.Any(m =>
                    m.DeclaringType.Name == "BoatCustomParts" && m.Name == "RefreshPartsWithOrder"
                ),
            "Sail and part edits must wake the allocator without shipyard polling."
        );
        Check(
            targets.Any(m =>
                m.DeclaringType.Name == "SaveableBoatCustomization" && m.Name == "LoadData"
            )
                && CalledMethods(invalidation.GetMethod("Postfix", all))
                    .Any(m => m.Name == "InvalidateInventory"),
            "Save loading, order cancellation and discharge must refresh the restored boat."
        );
        var groupCleanup = CalledMethods(group.GetMethod("CleanUp", all)).ToArray();
        Check(
            groupCleanup.Any(m => m.DeclaringType == group && m.Name == "Dispose")
                && groupCleanup.Any(m => m.DeclaringType == owned && m.Name == "Retire"),
            "Stale-control cleanup must distinguish lost owners from broken live controls."
        );
        foreach (var method in new[] { tick, manager.GetMethod("OnDestroy", all) })
            Check(
                CalledMethods(method).Any(m => m.Name == "ToArray"),
                "Cleanup must tolerate groups retiring during callbacks."
            );
        Check(
            CalledMethods(manager.GetMethod("InvalidateInventory", all))
                .Any(m => m.Name == "NativeBindingComplete"),
            "Native rebinding must preserve controllers beneath hidden mount-owned winches."
        );
        var rebound = CalledMethods(owned.GetMethod("NativeBindingComplete", all)).ToArray();
        Check(
            rebound.Any(m => m.Name == "get_activeInHierarchy")
                && rebound.Any(m => m.Name == "Detach"),
            "Hidden native bindings must detach controllers."
        );
        var adopt = owned.GetMethod("Adopt", all);
        CheckOrderedCalls(adopt, "Detach", "Destroy", "Bind");
        var publish = assembly
            .GetType("MoreSailwindSails.FishermansStay.FishermansStayControls", true)
            .GetMethod("OnControlsChanged", all);
        foreach (string field in new[] { "reefWinch", "leftAngleWinch", "rightAngleWinch" })
            Check(
                Instructions(publish).Any(i => i.Operand is FieldInfo f && f.Name == field),
                "Template replacement leaves a stale native mount array: " + field
            );
        var refresh = group
            .GetMethods(all)
            .Single(m => m.Name == "Allocate" && m.GetParameters().Length == 1);
        var refreshCalls = CalledMethods(refresh).ToArray();
        foreach (string resolver in new[] { "SheetResolver", "HalyardResolver" })
            Check(
                refreshCalls.Any(m => m.DeclaringType.Name == resolver && m.Name == "Resolve"),
                "Coordinator bypasses " + resolver
            );
        CheckOrderedCalls(refresh, "Resolve", "Allocate", "Apply");
        CheckOrderedCalls(owned.GetMethod("Prepare", all), "Create");
        CheckOrderedCalls(group.GetMethod("Apply", all), "Prepare", "Adopt", "Position", "Show");
        Check(
            CalledMethods(group.GetMethod("Release", all))
                .Any(m => m.Name == "Release" && m.DeclaringType.Name == "WinchAllocator"),
            "Pair cleanup bypasses shared ledger."
        );
        foreach (string family in new[] { "FishermansFlyingSail", "FishermansStaysail" })
        {
            var type = assembly.GetType($"MoreSailwindSails.Sails.{family}.{family}Rigging", true);
            foreach (string method in new[] { "AttachControls", "Bind", "OnDestroy" })
                Check(
                    !CalledMethods(type.GetMethod(method, all))
                        .Any(m => m.DeclaringType == manager || m.DeclaringType == owned),
                    family
                        + " must use its mounting Mast's controls rather than independent clones or placement searches."
                );
            Check(
                !type.GetFields(all).Any(field => field.FieldType == owned.MakeArrayType()),
                family + " retains independent owned winches."
            );
        }
        var stay = assembly.GetType("MoreSailwindSails.FishermansStay.FishermansStay", true);
        foreach (
            var cleanup in new[]
            {
                manager.GetMethod("OnDestroy", all),
                stay.GetMethod("Destroy", all),
            }
        )
            Check(
                CalledMethods(cleanup).Any(m => m.DeclaringType == group && m.Name == "Dispose")
                    && CalledMethods(group.GetMethod("Dispose", all))
                        .Any(m => m.DeclaringType == owned && m.Name == "Dispose")
                    && !CalledMethods(cleanup).Any(m => m.Name is "Retire" or "Unregister"),
                cleanup.DeclaringType.Name + " must use final disposal during destruction."
            );
        Check(
            CalledMethods(stay.GetMethod("Create", all))
                .Any(m => m.DeclaringType == manager && m.Name == "Configure"),
            "Native sails on stays lack physical mast references."
        );
        foreach (
            var consumer in new[]
            {
                stay,
                fitted,
                assembly.GetType(
                    "MoreSailwindSails.Sails.FishermansFlyingSail.FishermansFlyingSailRigging",
                    true
                ),
                assembly.GetType(
                    "MoreSailwindSails.Sails.LooseFootedSpritsail.LooseFootedSpritsailRigging",
                    true
                ),
            }
        )
        {
            var management = consumer
                .GetMethods(all | BindingFlags.DeclaredOnly)
                .SelectMany(m => CalledMethods(m))
                .Where(m => m.DeclaringType == manager)
                .ToArray();
            Check(
                management.Any(m => m.Name == "Register")
                    && !management.Any(m => m.Name == "Create"),
                consumer.Name
                    + " must register its donors and delegate winch creation to the group."
            );
        }
        Check(
            assembly.GetType("MoreSailwindSails.Controls.WinchPlacementGeometry") == null,
            "Generated placement remains in the plugin."
        );
        var createCalls = CalledMethods(manager.GetMethod("Create", all)).ToArray();
        Check(
            createCalls.Any(m => m.Name == "Sources")
                && createCalls.Any(m => m.Name == "FirstOrDefault"),
            "Stay startup must clone its existing donor assets independently of placement availability."
        );
        Check(
            assembly.GetType("MoreSailwindSails.Controls.WinchBootstrapTemplates") == null,
            "Obsolete placement source searches remain in bootstrap."
        );
        Check(
            CalledMethods(manager.GetMethod("Configure", all)).Any(m => m.Name == "PhysicalMast"),
            "Stay allocation must resolve the aft physical base mast."
        );
        var native = assembly.GetType(
            "MoreSailwindSails.Controls.Discovery.NativeWinchInventory",
            true
        );
        var usable = native.GetMethod("Usable", all);
        CheckOrderedCalls(
            native.GetMethod("Refresh", all),
            "GetComponentsInChildren",
            "RefreshSeats"
        );
        CheckOrderedCalls(
            native.GetMethod("RefreshSeats", all),
            "get_Count",
            "Any",
            "RebuildSeats"
        );
        var show = usable.GetParameters()[0].ParameterType.GetMethod("ShowWinch", all);
        foreach (string component in new[] { "Renderer", "Collider" })
            Check(
                CalledMethods(show)
                    .Any(m => m.Name == "set_enabled" && m.DeclaringType.Name == component),
                "Installed ShowWinch visibility contract changed."
            );
        Console.WriteLine(
            "PASS (structural): paired binding, controller-preserving retirement/replacement, final disposal without rope reparenting, native mount references, all ownership paths and generated-search removal. Unity lifecycle remains unexecuted."
        );
    }

    private static void CheckLastArgument(
        MethodInfo method,
        string callee,
        OpCode argument,
        int count
    )
    {
        var instructions = Instructions(method).ToArray();
        var calls = Enumerable
            .Range(1, instructions.Length - 1)
            .Where(i => instructions[i].Operand is MethodInfo m && m.Name == callee)
            .ToArray();
        Check(
            calls.Length == count && calls.All(i => instructions[i - 1].Code == argument),
            method.DeclaringType.Name
                + "."
                + method.Name
                + " loses the preservation policy at "
                + callee
        );
    }

    private static void CheckOrderedCalls(MethodInfo method, params string[] names)
    {
        var calls = CalledMethods(method).ToArray();
        int previous = -1;
        foreach (string name in names)
        {
            int index = Array.FindIndex(calls, m => m.Name == name);
            Check(index > previous, method.Name + " must call " + string.Join(" before ", names));
            previous = index;
        }
    }

    private static void Check(bool valid, string message)
    {
        if (!valid)
            throw new Exception(message);
    }
}
