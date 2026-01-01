using Il2CppSLZ.ModIO.ApiModels;
using MelonLoader;
using Spiderman.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using GameObject = UnityEngine.GameObject;

namespace Spiderman
{
    public class SpidermanAssets
    {
        public static GameObject sixDOFSeat;
        public static GameObject webLine;
        public static GameObject grip;
        public static GameObject webReticleObject;

        public static AudioClip webShotLow;
        public static AudioClip webShotHigh;

        public static void LoadAssets(AssetBundle bundle) {
            sixDOFSeat = bundle.LoadPersistentAsset<GameObject>("assets/spiderman/6dofseat.prefab");
            webLine = bundle.LoadPersistentAsset<GameObject>("assets/spiderman/webline.prefab");
            grip = bundle.LoadPersistentAsset<GameObject>("assets/spiderman/spheregrip.prefab");
            webReticleObject = bundle.LoadPersistentAsset<GameObject>("assets/spiderman/webreticleobject.prefab");

            webShotHigh = bundle.LoadPersistentAsset<AudioClip>("assets/spiderman/webshot_high.ogg");
            webShotLow = bundle.LoadPersistentAsset<AudioClip>("assets/spiderman/webshot_low.ogg");
        }
    }
}
