using BoneLib;
using BoneLib.BoneMenu;
using HarmonyLib;
using Il2CppSLZ.Data;
using Il2CppSLZ.Interaction;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Rig;
using Il2CppSLZ.Vehicle;
using MelonLoader;
using Spiderman.Module;
using Spiderman.Utilities;
using System.Collections;
using UnityEngine;

namespace Spiderman
{
    [HarmonyPatch(typeof(RigManager), "Awake")]
    public static class RigmanagerAwakePatch {
        public static void Postfix(RigManager __instance) {
            if (!SpidermanMainClass.rigManager) {
                SpidermanMainClass.sixDofManager = new SixDofManager(__instance);
                SpidermanMainClass.webShootManager = new WebShootManager(__instance, true);

                SpidermanMainClass.rigManager = __instance;
            }
            
        }
    }

    public enum InputSetting {
        DOUBLE_TRIGGER,
        DOUBLE_GRIP
    }

    public enum WebSetting {
        REEL,
        AUTOPULL,
        NONE
    }

    public enum WebHoldSetting {
        KEEP_DISTANCE,
        SHORTEN_DISTANCE
    }

    public class SpidermanMainClass : MelonMod
    {

        public static RigManager rigManager;

        public static SixDofManager sixDofManager;
        public static WebShootManager webShootManager;

        public static float pullStrength = 100f;
        public static float maxForce = 1400f;
        public static float zipMultiplier = 1f;

        public static bool auto6Dof = false;

        public static InputSetting inputSetting = InputSetting.DOUBLE_TRIGGER;
        public static WebSetting webSetting = WebSetting.REEL;
        public static WebHoldSetting webHoldSetting = WebHoldSetting.KEEP_DISTANCE;

        public static bool playSounds = true;
        public static bool showWeb = true;
        public static bool increasedStrength = true;
        public static bool showReticle = true;
        public static bool wallClimbing = true;
        public static bool enabled = true;

        static MelonPreferences_Category mainCategory = MelonPreferences.CreateCategory("SpidermanModSwipez");
        static MelonPreferences_Entry<InputSetting> inputSettingPref = mainCategory.CreateEntry<InputSetting>("inputSetting", InputSetting.DOUBLE_TRIGGER, "Input Setting");
        static MelonPreferences_Entry<WebSetting> webSettingPref = mainCategory.CreateEntry<WebSetting>("webSetting", WebSetting.REEL, "Web Setting");
        static MelonPreferences_Entry<WebHoldSetting> webHoldPref = mainCategory.CreateEntry<WebHoldSetting>("webHoldSetting", WebHoldSetting.KEEP_DISTANCE, "Web Hold Setting");
        static MelonPreferences_Entry<bool> sixDofBindPref = mainCategory.CreateEntry<bool>("SixDofBind", false);
        static MelonPreferences_Entry<bool> playSoundsPref = mainCategory.CreateEntry<bool>("playSounds", true);
        static MelonPreferences_Entry<bool> showWebPref = mainCategory.CreateEntry<bool>("showWeb", true);
        static MelonPreferences_Entry<bool> increasedStrengthPref = mainCategory.CreateEntry<bool>("increasedStrength", true);
        static MelonPreferences_Entry<bool> showReticlePref = mainCategory.CreateEntry<bool>("showReticle", true);
        static MelonPreferences_Entry<bool> enabledPref = mainCategory.CreateEntry<bool>("enabled", true);
        static MelonPreferences_Entry<bool> wallClimbingPref = mainCategory.CreateEntry<bool>("wallClimbing", true);

        public override void OnInitializeMelon()
        {

            enabled = enabledPref.Value;
            inputSetting = inputSettingPref.Value;
            webSetting = webSettingPref.Value;
            webHoldSetting = webHoldPref.Value;
            WebShootManager.sixDofBind = sixDofBindPref.Value;
            playSounds = playSoundsPref.Value;
            showWeb = showWebPref.Value;
            increasedStrength = increasedStrengthPref.Value;
            showReticle = showReticlePref.Value;
            wallClimbing = wallClimbingPref.Value;

            AssetBundle targetBundle;

            if (HelperMethods.IsAndroid())
            {
                targetBundle = BundleUtilities.LoadBundleFromInternalAssembly("spiderman.android.assets");
            }
            else {
                targetBundle = BundleUtilities.LoadBundleFromInternalAssembly("spiderman.assets");
            }

            SpidermanAssets.LoadAssets(targetBundle);

            Page mainCategory = Page.Root.CreatePage("Spiderman", Color.red);

            mainCategory.CreateBool("Enabled", Color.green, enabled, (b) =>
            {
                enabledPref.Value = b;
                enabled = b;
                SpidermanMainClass.mainCategory.SaveToFile(false);

                Player.RigManager.SwapAvatarCrate(Player.RigManager.AvatarCrate.Barcode);
            });

            mainCategory.CreateEnum("Input Setting", Color.yellow, inputSetting, (inputSetting) =>
            {
                SpidermanMainClass.inputSetting = (InputSetting) inputSetting;
                inputSettingPref.Value = (InputSetting) inputSetting;
                SpidermanMainClass.mainCategory.SaveToFile(false);
            });
            mainCategory.CreateEnum("Web Setting", Color.yellow, webSetting, (webSetting) =>
            {
                SpidermanMainClass.webSetting = (WebSetting) webSetting;
                webSettingPref.Value = (WebSetting) webSetting;
                SpidermanMainClass.mainCategory.SaveToFile(false);
            });
            mainCategory.CreateEnum("Web Hold Setting", Color.yellow, webHoldSetting, (webHoldSetting) =>
            {
                SpidermanMainClass.webHoldSetting = (WebHoldSetting) webHoldSetting;
                webHoldPref.Value = (WebHoldSetting) webHoldSetting;
                SpidermanMainClass.mainCategory.SaveToFile(false);
            });

            mainCategory.CreateFloat("Zip Multiplier", Color.yellow, zipMultiplier, 0.1f, 0, 100, (zipMult) =>
            {
                zipMultiplier = zipMult;
            });

            mainCategory.CreateBool("Six Dof Bind", Color.yellow, WebShootManager.sixDofBind, (b) =>
            {
                WebShootManager.sixDofBind = b;
                sixDofBindPref.Value = b;
                SpidermanMainClass.mainCategory.SaveToFile(false);
            });

            mainCategory.CreateBool("Play Sounds", Color.green, playSounds, (b) =>
            {
                playSounds = b;
                playSoundsPref.Value = b;
                SpidermanMainClass.mainCategory.SaveToFile(false);
            });

            mainCategory.CreateBool("Show Web", Color.green, showWeb, (b) =>
            {
                showWeb = b;
                showWebPref.Value = b;
                SpidermanMainClass.mainCategory.SaveToFile(false);
            });

            mainCategory.CreateBool("Increased Strength", Color.green, increasedStrength, (b) =>
            {
                increasedStrength = b;
                increasedStrengthPref.Value = b;
                SpidermanMainClass.mainCategory.SaveToFile(false);

                Player.RigManager.SwapAvatarCrate(Player.RigManager.AvatarCrate.Barcode);
            });

            mainCategory.CreateBool("Wall Climbing", Color.green, wallClimbing, (b) =>
            {
                wallClimbing = b;
                wallClimbingPref.Value = b;
                SpidermanMainClass.mainCategory.SaveToFile(false);
            });

            mainCategory.CreateBool("Show Reticle", Color.green, showReticle, (b) =>
            {
                showReticle = b;
                showReticlePref.Value = b;
                SpidermanMainClass.mainCategory.SaveToFile(false);
            });

            if (FindMelon("LabFusion", "Lakatrazz") != null)
            {
                LoadModule();
            }
        }

        private static void LoadModule()
        {
            LabFusion.SDK.Modules.ModuleManager.RegisterModule<SpidermanModule>();
        }

        public override void OnUpdate()
        {
            webShootManager?.Update();



            /*if (Input.GetKeyDown(KeyCode.O)) {
                if (!sixDofManager.IsCurrentlyFreeRotation())
                {
                    sixDofManager.FreeRotation();
                }
                else {
                    sixDofManager.LockRotation();
                }
            }*/
        }
    }
}