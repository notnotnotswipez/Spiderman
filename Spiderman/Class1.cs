using BoneLib.BoneMenu;
using HarmonyLib;
using Il2CppSLZ.Data;
using Il2CppSLZ.Interaction;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Rig;
using Il2CppSLZ.Vehicle;
using MelonLoader;
using Spiderman.Utilities;
using System.Collections;
using UnityEngine;

namespace Spiderman
{
    [HarmonyPatch(typeof(RigManager), "Awake")]
    public static class RigmanagerAwakePatch {
        public static void Postfix(RigManager __instance) {
            if (!Class1.rigManager) {
                Class1.sixDofManager = new SixDofManager(__instance);
                Class1.webShootManager = new WebShootManager(__instance);

                Class1.rigManager = __instance;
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

    public class Class1 : MelonMod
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

        static MelonPreferences_Category mainCategory = MelonPreferences.CreateCategory("SpidermanModSwipez");
        static MelonPreferences_Entry<InputSetting> inputSettingPref = mainCategory.CreateEntry<InputSetting>("inputSetting", InputSetting.DOUBLE_TRIGGER, "Input Setting");
        static MelonPreferences_Entry<WebSetting> webSettingPref = mainCategory.CreateEntry<WebSetting>("webSetting", WebSetting.REEL, "Web Setting");
        static MelonPreferences_Entry<WebHoldSetting> webHoldPref = mainCategory.CreateEntry<WebHoldSetting>("webHoldSetting", WebHoldSetting.KEEP_DISTANCE, "Web Hold Setting");
        static MelonPreferences_Entry<bool> sixDofBindPref = mainCategory.CreateEntry<bool>("SixDofBind", false);

        public override void OnInitializeMelon()
        {


            inputSetting = inputSettingPref.Value;
            webSetting = webSettingPref.Value;
            webHoldSetting = webHoldPref.Value;
            WebShootManager.sixDofBind = sixDofBindPref.Value;

            AssetBundle targetBundle = BundleUtilities.LoadBundleFromInternalAssembly("spiderman.assets");

            SpidermanAssets.LoadAssets(targetBundle);

            Page mainCategory = Page.Root.CreatePage("Spiderman", Color.red);
            mainCategory.CreateEnum("Input Setting", Color.yellow, inputSetting, (inputSetting) =>
            {
                Class1.inputSetting = (InputSetting) inputSetting;
                inputSettingPref.Value = (InputSetting) inputSetting;
                Class1.mainCategory.SaveToFile(false);
            });
            mainCategory.CreateEnum("Web Setting", Color.yellow, webSetting, (webSetting) =>
            {
                Class1.webSetting = (WebSetting) webSetting;
                webSettingPref.Value = (WebSetting) webSetting;
                Class1.mainCategory.SaveToFile(false);
            });
            mainCategory.CreateEnum("Web Hold Setting", Color.yellow, webHoldSetting, (webHoldSetting) =>
            {
                Class1.webHoldSetting = (WebHoldSetting) webHoldSetting;
                webHoldPref.Value = (WebHoldSetting) webHoldSetting;
                Class1.mainCategory.SaveToFile(false);
            });

            mainCategory.CreateFloat("Zip Multiplier", Color.yellow, zipMultiplier, 0.1f, 0, 100, (zipMult) =>
            {
                zipMultiplier = zipMult;
            });

            mainCategory.CreateBool("Six Dof Bind", Color.yellow, WebShootManager.sixDofBind, (b) =>
            {
                WebShootManager.sixDofBind = b;
                sixDofBindPref.Value = b;
                Class1.mainCategory.SaveToFile(false);
            });
            
        }

        public override void OnUpdate()
        {
            webShootManager?.Update();



            if (Input.GetKeyDown(KeyCode.O)) {
                if (!sixDofManager.IsCurrentlyFreeRotation())
                {
                    sixDofManager.FreeRotation();
                }
                else {
                    sixDofManager.LockRotation();
                }
            }
        }




        
    }
}