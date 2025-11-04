using Il2CppSLZ.Marrow;
using Il2CppSLZ.Vehicle;
using MelonLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Spiderman
{
    public class SixDofManager
    {

        public RigManager targetManager;
        public GameObject activeSeat;

        public static float drag = 25f;
        

        public SixDofManager(RigManager rigManager) {
            this.targetManager = rigManager;
            
        }

        public bool IsCurrentlyFreeRotation() {
            return activeSeat != null;
        }

        public void LockRotation() {
            if (targetManager.activeSeat) {
                targetManager.activeSeat.EgressRig(true);
            }
            GameObject.Destroy(activeSeat);
        }

        public void FreeRotation() {
            if (IsCurrentlyFreeRotation()) {
                if (!targetManager.activeSeat)
                {
                    GameObject.Destroy(activeSeat);
                }
                else {
                    return;
                }
            }

            activeSeat = GameObject.Instantiate(SpidermanAssets.sixDOFSeat);

            activeSeat.transform.position = targetManager.physicsRig.m_pelvis.position;
            activeSeat.transform.rotation = targetManager.physicsRig.m_pelvis.rotation;

            Seat seat = activeSeat.GetComponent<Seat>();
            seat.footLf.transform.position = targetManager.animationRig.m_footLf.position;
            seat.footRt.transform.position = targetManager.animationRig.m_footRt.position;

            seat.blockUnseatAction = true;

            SphereCollider rightSphereCol = seat.footRt.gameObject.AddComponent<SphereCollider>();
            SphereCollider leftSphereCol = seat.footRt.gameObject.AddComponent<SphereCollider>();
            leftSphereCol.radius = 0.1f;
            rightSphereCol.radius = 0.1f;

            leftSphereCol.center += new Vector3(0, 0.05f, 0);
            rightSphereCol.center += new Vector3(0, 0.05f, 0);

            Rigidbody activeSeatBody = activeSeat.GetComponent<Rigidbody>();

            activeSeatBody.isKinematic = true;
            activeSeatBody.angularDrag = drag;

            foreach (var collider in activeSeat.GetComponentsInChildren<Collider>())
            {
                collider.isTrigger = true;
            }

            MelonCoroutines.Start(WaitAndSit(seat));
        }


        public IEnumerator WaitAndSit(Seat targetSeat)
        {
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }

            targetSeat.seatRb.isKinematic = false;

            foreach (var collider in targetSeat.GetComponentsInChildren<Collider>())
            {
                if (!collider.TryCast<BoxCollider>())
                {
                    collider.isTrigger = false;
                }
            }

            targetSeat.IngressRig(targetManager);


        }
    }
}
