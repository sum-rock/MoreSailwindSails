using System;
using MoreSailwindSails.Controls;
using MoreSailwindSails.Controls.Placement;
using MoreSailwindSails.Controls.Runtime;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.Controls;

// Models startup, shipyard editing and dormant sailing with the production schedules.
internal static class WinchRefreshChecks
{
    internal static void Run()
    {
        CheckShipyard();
        var updates = new WinchUpdateSchedule();
        updates.Request();
        var ledger = new WinchReservations();
        var owner = new object();
        var pair = new WinchCandidate
        {
            Id = "pair",
            Supported = true,
            Vacant = true,
            Seats = new[]
            {
                new WinchSeat(
                    identity: 1,
                    aliases: new object[] { 11 },
                    position: Vector3.zero,
                    rotation: Quaternion.identity
                ),
                new WinchSeat(
                    identity: 2,
                    aliases: null,
                    position: Vector3.right,
                    rotation: Quaternion.identity
                ),
            },
        };
        WinchCandidate current = null;
        int passes = 0,
            retries = 0;
        for (int frame = 0; frame < 600; frame++)
        {
            if (!updates.Begin(now: frame / 60f, editing: false))
                continue;
            passes++;
            if (updates.Rediscover)
                retries++;
            current = WinchPlacementPolicy
                .Resolve(ledger: ledger, owner: owner, current: current, native: new[] { pair })
                .Candidate;
            Check(current == pair, "Lost a valid pair during settlement.");
        }
        Check(
            !updates.Pending && passes == 4 && retries == 2 && ledger.EntriesCreated == 2,
            "Startup must settle without recreating unchanged claims."
        );
        Console.WriteLine(
            "PASS: four allocation passes in 600 simulated sailing frames, two delayed snapshots, no reservation churn."
        );
        pair.Vacant = false;
        Check(
            WinchPlacementPolicy
                .Resolve(ledger: ledger, owner: owner, current: current, native: new[] { pair })
                .Candidate == null
                && ledger.Count == 0,
            "Native reclaim did not release the whole pair."
        );
        pair.Vacant = true;
        current = WinchPlacementPolicy
            .Resolve(ledger: ledger, owner: owner, current: null, native: new[] { pair })
            .Candidate;
        Check(current == pair && ledger.Count == 2, "Freed seats did not recover.");
        long allocations = ledger.EntriesCreated;
        Check(
            ledger.TryAcquireSeats(owner: owner, seats: pair.Seats)
                && ledger.EntriesCreated == allocations,
            "Unchanged acquisition recreated entries."
        );
        Check(
            !ledger.TryAcquireSeats(owner: owner, seats: new[] { pair.Seats[0], pair.Seats[0] })
                && ledger.HoldsSeats(owner: owner, seats: pair.Seats),
            "Failed replacement discarded an existing claim."
        );
        ledger.Release(owner: owner);
        Check(
            !ledger.HoldsSeats(owner: owner, seats: pair.Seats),
            "Released owner retained unclaimed controls."
        );
    }

    private static void CheckShipyard()
    {
        var updates = new WinchUpdateSchedule();
        updates.Request();
        int passes = 0;
        for (int frame = 0; frame < 300; frame++)
        {
            if (updates.Begin(now: frame / 60f, editing: true))
                passes++;
            Check(updates.Pending, "Shipyard went dormant.");
        }
        Check(passes == 6, "Idle previews need only the initial frames and one sweep per second.");
        updates.Request();
        Check(updates.Begin(now: 4.99f, editing: true), "Shipyard edit was delayed.");
        updates.Request(); // LoadData restores the boat on discharge.
        Check(updates.Begin(now: 5f, editing: false), "Missing exit pass.");
        Check(updates.Begin(now: 5.1f, editing: false), "Missing deferred cleanup.");
        Check(!updates.Begin(now: 6f, editing: false), "Delayed retry ran early.");
        Check(updates.Begin(now: 6.2f, editing: false), "Missing delayed discovery.");
        Check(
            updates.Begin(now: 7.3f, editing: false) && !updates.Pending,
            "An exhausted boat must stop retrying even without a free seat."
        );
        Check(!updates.Begin(now: 500f, editing: false), "Time alone woke a settled boat.");
        updates.Request();
        Check(updates.Begin(now: 501f, editing: false), "Reconfiguration did not wake the boat.");
        updates.Request();
        Check(
            updates.Begin(now: 501.1f, editing: false)
                && updates.Begin(now: 501.2f, editing: false),
            "A second change during settlement did not restart the schedule."
        );
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
