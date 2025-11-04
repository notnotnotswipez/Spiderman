using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Spiderman.Utilities
{
    public static class JointExtensions
    {

        public static void SetLinearDrive(this ConfigurableJoint joint, float drive, float damp) {
            joint.linearLimitSpring = new SoftJointLimitSpring()
            {
                spring = drive,
                damper = damp
            };
        }

        public static void SetConnectedPoint(this ConfigurableJoint joint, Vector3 pos) {
            joint.autoConfigureConnectedAnchor = false;

            if (joint.connectedBody)
            {
                joint.connectedAnchor = joint.connectedBody.transform.InverseTransformPoint(pos);
            }
            else {
                joint.connectedAnchor = pos;
            }
        }

        public static Vector3 GetConnectedPoint(this ConfigurableJoint joint) {
            if (joint.connectedBody)
            {
                return joint.connectedBody.transform.TransformPoint(joint.connectedAnchor);
            }
            
            return joint.connectedAnchor;
        }

        public static void SetLinearLimit(this ConfigurableJoint joint, float distance) {
            joint.linearLimit = new SoftJointLimit() {
                limit = distance
            };
        }

        public static void SetMotion(this ConfigurableJoint joint, ConfigurableJointMotion motion) {
            joint.xMotion = motion;
            joint.yMotion = motion;
            joint.zMotion = motion;
        }

        public static void SetRotation(this ConfigurableJoint joint, ConfigurableJointMotion motion)
        {
            joint.angularXMotion = motion;
            joint.angularYMotion = motion;
            joint.angularZMotion = motion;
        }

        public static void SetRotDrives(this ConfigurableJoint joint, float spring, float damp)
        {
            joint.angularXDrive = new JointDrive()
            {
                positionSpring = spring,
                positionDamper = damp,
                maximumForce = float.PositiveInfinity
            };

            joint.angularYZDrive = joint.angularXDrive;

            
        }

        public static void SetPosDrives(this ConfigurableJoint joint, float spring, float damp, float maxForce)
        {
            joint.xDrive = new JointDrive()
            {
                positionSpring = spring,
                positionDamper = damp,
                maximumForce = maxForce
            };

            joint.yDrive = joint.xDrive;
            joint.zDrive = joint.xDrive;

        }
    }
}
