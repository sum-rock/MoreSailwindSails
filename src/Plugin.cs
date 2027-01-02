using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace MoreSailwindSails
{
    [BepInPlugin(PluginGuid, PluginName, PluginRuntimeVersion)]
    [BepInDependency(
        "com.nandbrew.shipyardexpansion",
        BepInDependency.DependencyFlags.SoftDependency
    )]
    [BepInDependency("pr0skynesis.sailinfo", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.august.moresailwindsails";
        public const string PluginName = "MoreSailwindSails";
        public const string PluginVersion = "0.6.0";

        // BepInEx 5 accepts numeric System.Version metadata, not prerelease labels.
        public const string PluginRuntimeVersion = "0.6.0";

        internal static ManualLogSource Log { get; private set; }
        internal static bool ForceSheetFallbacks { get; private set; }
        internal static bool ShowReefingRopes { get; private set; } = true;
        private ConfigEntry<bool> showSpritsailBadTackNotice;
        private Sails.LooseFootedSpritsail.LooseFootedSpritsailNotice spritsailNotice;
        private ConfigEntry<KeyboardShortcut> captureWinchPosition;
        private ConfigEntry<bool> enableWinchMountOverlay;
        private ConfigEntry<KeyboardShortcut> toggleWinchMountOverlay;
        private ConfigEntry<KeyboardShortcut> toggleWinchModelPreview;
        private Utils.WinchMountOverlay winchMountOverlay;

        private void Awake()
        {
            Log = Logger;
            ConfigureStartupSettings(config: Config);
            showSpritsailBadTackNotice = Config.Bind(
                section: "Interface",
                key: "ShowSpritsailBadTackNotice",
                defaultValue: true,
                description: "Show a small bottom-right notice when a deployed spritsail on your current boat is on the bad tack. It fades out over two seconds after 30 seconds. Disabling this does not change the force penalty."
            );
            spritsailNotice =
                gameObject.AddComponent<Sails.LooseFootedSpritsail.LooseFootedSpritsailNotice>();
            captureWinchPosition = Config.Bind(
                "Diagnostics",
                "CaptureWinchPosition",
                new KeyboardShortcut(KeyCode.F9),
                "Aim at a boat surface and press this key to log its boat-relative position and normal. Set to None to disable."
            );
            enableWinchMountOverlay = Config.Bind(
                section: "Diagnostics",
                key: "EnableWinchMountOverlay",
                defaultValue: false,
                description: "Enable the winch mount diagnostic tool. Use its shortcut to select a boat and toggle wireframes."
            );
            toggleWinchMountOverlay = Config.Bind(
                section: "Diagnostics",
                key: "ToggleWinchMountOverlay",
                defaultValue: new KeyboardShortcut(KeyCode.F8),
                description: "Aim at a boat within 10 metres and press to show its winch locations; press again to hide. Requires EnableWinchMountOverlay. Set to None to disable the shortcut."
            );
            toggleWinchModelPreview = Config.Bind(
                section: "Diagnostics",
                key: "ToggleWinchModelPreview",
                defaultValue: new KeyboardShortcut(
                    mainKey: KeyCode.F8,
                    modifiers: new[] { KeyCode.LeftShift }
                ),
                description: "Toggle winch model previews while the winch mount overlay is open. Purple boxes continue to mark fallbacks. Set to None to disable the shortcut."
            );
            var harmony = new Harmony(PluginGuid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Compatibility.Patches.ShipyardExpansionSpritsailFlipPatch.Install(harmony: harmony);
            Sails.FishermansStaysail.Patches.FishermansStaysailSailInfoPatch.Install(harmony);
            Compatibility.Patches.SailInfoNamesPatch.Install(harmony: harmony);
            Compatibility.Patches.SailInfoWinchColorsPatch.Install(harmony: harmony);
            Logger.LogInfo($"{PluginName} {PluginVersion} loaded!");
        }

        // Snapshot once at startup; runtime config edits take effect after restarting the game.
        internal static void ConfigureStartupSettings(ConfigFile config)
        {
            ShowReefingRopes = config
                .Bind(
                    section: "Appearance",
                    key: "ShowReefingRopes",
                    defaultValue: true,
                    description: "Show reef nettles and pendants on Topsail Gaffs and brailing lines on Loose Footed Spritsails. Hiding these ropes leaves cringles, hoops, ties and working controls in place. Requires a game restart."
                )
                .Value;
            ForceSheetFallbacks = config
                .Bind(
                    section: "Diagnostics",
                    key: "ForceSheetFallbacks",
                    defaultValue: false,
                    description: "Force sheet winches to use fallback positions for Fisherman's Staysails, Fisherman's Flying Sails, Loose Footed Spritsails, Spencers and any sail on a Fisherman's Stay. Topsail Gaffs and halyard winches are unaffected. Sheet winches stay hidden if no free fallback pair fits the sail. Requires a game restart."
                )
                .Value;
        }

        private void LateUpdate()
        {
            spritsailNotice.enabled = showSpritsailBadTackNotice.Value;
            if (captureWinchPosition.Value.IsDown())
                Utils.LogFallbackWinchPlacement.Capture();
            if (!enableWinchMountOverlay.Value)
            {
                RemoveOverlay();
                return;
            }
            if (!winchMountOverlay)
                winchMountOverlay = gameObject.AddComponent<Utils.WinchMountOverlay>();
            winchMountOverlay.PreviewShortcut = toggleWinchModelPreview.Value.ToString();
            if (toggleWinchModelPreview.Value.IsDown())
                winchMountOverlay.ToggleModels();
            else if (toggleWinchMountOverlay.Value.IsDown())
                winchMountOverlay.Toggle();
        }

        private void OnDisable()
        {
            if (spritsailNotice)
                spritsailNotice.enabled = false;
            RemoveOverlay();
        }

        private void RemoveOverlay()
        {
            if (!winchMountOverlay)
                return;
            winchMountOverlay.enabled = false;
            Destroy(winchMountOverlay);
            winchMountOverlay = null;
        }
    }
}
