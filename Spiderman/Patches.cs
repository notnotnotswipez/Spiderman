using BoneLib;
using HarmonyLib;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Utilities;
using MelonLoader;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Avatar = Il2CppSLZ.VRMK.Avatar;

namespace Spiderman
{
    [HarmonyPatch(typeof(WorldGrip), nameof(WorldGrip.ValidateGripScore))]
    public class CheckWorldGripTest
    {

        public static void Postfix(WorldGrip __instance, Hand hand, SimpleTransform handTransform, ref Il2CppSystem.ValueTuple<float, float, Vector3, Vector3> __result)
        {
            if (!SpidermanMainClass.enabled || !SpidermanMainClass.wallClimbing) {
                return;
            }

            Vector3 euler = handTransform.forward;
            Transform transform = hand.palmPositionTransform;
            if (Physics.Raycast(transform.position, transform.forward, out var hit, 0.1f, 37953))
            {
                if (hit.collider.attachedRigidbody) {
                    return;
                }
                float dotSimilarity = Vector3.Dot(-transform.forward, hit.normal);

                if (dotSimilarity > 0.8f)
                {
                    __result = new Il2CppSystem.ValueTuple<float, float, Vector3, Vector3>(1.75f, 1, euler, euler);
                }
            }
        }
    }

    [HarmonyPatch(typeof(Avatar), nameof(Avatar.RefreshBodyMeasurements), new Type[0])]
    public class AvatarComputeStats
    {
        public static void Postfix(Avatar __instance)
        {
            if (!SpidermanMainClass.enabled) {
                return;
            }
            if (!Player.RigManager) {
                return;
            }
            if (SpidermanMainClass.increasedStrength)
            {
                RigManager parentManager = __instance.GetComponentInParent<RigManager>();
                if (parentManager && parentManager.GetInstanceID() == Player.RigManager.GetInstanceID() && !__instance.TryCast<RealHeptaAvatar>())
                {
                    __instance._strengthUpper *= 10f;
                }
            }
        }
    }
}
