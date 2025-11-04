using Il2CppSLZ.Interaction;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Audio;
using Il2CppSLZ.Rig;
using MelonLoader;
using Spiderman.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Spiderman
{
    public class WebShootManager
    {

        public RigManager rigManager;
        public WebShooter leftShooter;
        public WebShooter rightShooter;

        public BaseController rightController;
        private bool debounce = false;

        public static bool sixDofBind = true;

        public WebShootManager(RigManager manager) {
            this.rigManager = manager;
            OpenControllerRig controllerRig = rigManager.controllerRig.TryCast<OpenControllerRig>();
            leftShooter = new WebShooter(rigManager.physicsRig.leftHand, controllerRig);
            rightShooter = new WebShooter(rigManager.physicsRig.rightHand, controllerRig);

            leftShooter.otherShooter = rightShooter;
            rightShooter.otherShooter = leftShooter;

            rightController = controllerRig.rightController;
        }

        public void Update() {
            if (!rigManager) {
                return;
            }
            leftShooter.Update();
            rightShooter.Update();

            if (!debounce)
            {
                if (rightController.GetThumbStickDown())
                {
                    debounce = true;

                    if (sixDofBind) {
                        if (!Class1.sixDofManager.IsCurrentlyFreeRotation())
                        {
                            Class1.sixDofManager.FreeRotation();
                        }
                        else
                        {
                            Class1.sixDofManager.LockRotation();
                        }
                    }
                }
            }
            else {
                if (!rightController.GetThumbStickDown()) {
                    debounce = false;
                }
            }

            if (Class1.auto6Dof) {
                if (Physics.Raycast(rigManager.physicsRig.m_pelvis.transform.position, Vector3.down, out var hit, rigManager.avatar.legLowerLength, 37953))
                {
                    if (!leftShooter.shot && !rightShooter.shot)
                    {
                        if (Class1.sixDofManager.IsCurrentlyFreeRotation())
                        {
                            Class1.sixDofManager.LockRotation();
                        }
                    }
                }
            }
        }
        
    }

    public class WebShooter {

        public Hand targetHand;
        public ConfigurableJoint joint;
        public GameObject webLineRenderer;
        public LineRenderer lineRenderer;
        public OpenControllerRig controllerRig;
        public Vector3 lastLocalPosition;
        RigManager rigManager;

        public bool shot = false;

        public BaseController targetController;

        float lastGestureTime = 0;
        float gestureWindow = 0.3f;
        bool gestureDebounce = false;

        int gesturePressedCount = 0;

        public WebShooter otherShooter;
        public AudioSource audioSource;

        GameObject spawnedGripFaker;

        float distance = 99f;

        public WebShooter(Hand hand, OpenControllerRig controllerRig) {
            this.targetHand = hand;
            webLineRenderer = GameObject.Instantiate(SpidermanAssets.webLine);
            webLineRenderer.SetActive(false);
            var audioSourceObj = new GameObject("WebSourceAudio");
            audioSource = audioSourceObj.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1;
            audioSource.volume = 1;
            audioSource.loop = false;

            audioSourceObj.transform.parent = targetHand.transform;
            audioSourceObj.transform.localPosition = Vector3.zero;
            audioSourceObj.transform.localRotation = Quaternion.identity;

            lineRenderer = webLineRenderer.GetComponent<LineRenderer>();
            this.controllerRig = controllerRig;

            if (hand.handedness == Il2CppSLZ.Marrow.Interaction.Handedness.LEFT)
            {
                targetController = controllerRig.leftController;
            }
            else {
                targetController = controllerRig.rightController;
            }

            rigManager = controllerRig.manager;

            spawnedGripFaker = GameObject.Instantiate(SpidermanAssets.grip);
            GenericGrip genericGrip = spawnedGripFaker.GetComponentInChildren<GenericGrip>();
            genericGrip.priority = 0;
        }

        public void Shoot() {
            if (targetHand.HasAttachedObject())
            {
                return;
            }

            if (Physics.Raycast(targetHand.transform.position, targetHand.transform.forward, out var info, 300f, 37953)) {
                joint = targetHand.gameObject.AddComponent<ConfigurableJoint>();
                joint.SetLinearDrive(5000, 100);
                joint.SetLinearLimit(info.distance);

                if (info.collider.attachedRigidbody) {
                    joint.connectedBody = info.collider.attachedRigidbody;
                }
                joint.autoConfigureConnectedAnchor = false;
                joint.SetConnectedPoint(info.point);

                joint.SetMotion(ConfigurableJointMotion.Limited);
                joint.SetRotation(ConfigurableJointMotion.Free);

                joint.anchor = Vector3.zero;

                distance = info.distance;

                shot = true;

                webLineRenderer?.SetActive(true);

                PlaySound();

                if (!Class1.auto6Dof) {
                    return;
                }

                if (info.point.y > targetHand.transform.position.y) {
                    if (!joint.connectedBody || joint.connectedBody.mass > controllerRig.manager.avatar._massTotal)
                    {
                        Class1.sixDofManager.FreeRotation();
                    }
                }
            }
        }

        public void PlaySound() {
            AudioClip targetClip = SpidermanAssets.webShotHigh;

            if (UnityEngine.Random.Range(0, 1) < 0.5f) {
                targetClip = SpidermanAssets.webShotLow;
            }

            float randomPitchMod = UnityEngine.Random.Range(0.8f, 1.2f);
            audioSource.pitch = randomPitchMod;
            audioSource.PlayOneShot(targetClip);
        }

        public void CheckGripFaker() {
            if (targetHand.HasAttachedObject()) {
                return;
            }
            if (Physics.Raycast(targetHand.transform.position, targetHand.palmPositionTransform.forward, out var info, 0.1f))
            {
                if (!spawnedGripFaker.active && !info.collider.attachedRigidbody) {
                    spawnedGripFaker.transform.position = info.point + info.normal * 0.01f;
                    spawnedGripFaker.transform.forward = info.normal;
                    spawnedGripFaker.SetActive(true);
                }
            }
            else {
                if (!targetHand.m_CurrentAttachedGO && !targetController.isBelowGripThreshold) {          
                    spawnedGripFaker.SetActive(false);
                }
            }
        }

        public void CheckZip() {
            Vector3 direction = lastLocalPosition - targetController.transform.localPosition;
            direction /= Time.deltaTime;
            if (direction.magnitude > 1.5) {
                if (shot)
                {
                    Vector3 toHand = targetHand.transform.position - joint.GetConnectedPoint();
                    float dot = Vector3.Dot(toHand.normalized, direction.normalized);
                    Vector3 power = toHand.normalized * direction.magnitude * Class1.zipMultiplier;

                    if (!joint.connectedBody)
                    {
                        rigManager.physicsRig.m_pelvis.GetComponent<Rigidbody>().AddForce(power * -1 * 20f, ForceMode.Impulse);
                    }
                    else {
                        joint.connectedBody.AddForce(power * 2f, ForceMode.Impulse);
                    }

                }
            }

            lastLocalPosition = targetController.transform.localPosition;
            
        }

        public void Update() {

            

            CheckZip();
            CheckGripFaker();

            if (targetHand.joint) {
                targetHand.joint.breakForce = float.PositiveInfinity;
                targetHand.joint.breakTorque = float.PositiveInfinity;
            }

            

            if (Class1.inputSetting == InputSetting.DOUBLE_TRIGGER) {

                if (targetController.isBelowGripThreshold)
                {
                    if (!gestureDebounce)
                    {
                        if (targetController._primaryAxis >= 0.85f)
                        {
                            UpdateGesture();
                        }
                    }
                    else
                    {
                        if (targetController._primaryAxis <= 0.5f)
                        {
                            gestureDebounce = false;
                        }
                    }
                }
            }
            else if (Class1.inputSetting == InputSetting.DOUBLE_GRIP) {
                if (!gestureDebounce)
                {
                    if (targetController.isBelowGripThreshold)
                    {
                        UpdateGesture();
                    }
                }
                else
                {
                    if (!targetController.isBelowGripThreshold)
                    {
                        gestureDebounce = false;
                    }
                }
            }
            


            if (shot && joint) {
                lineRenderer.SetPosition(0, targetHand.transform.position);
                lineRenderer.SetPosition(1, joint.GetConnectedPoint());

                float input = targetController._thumbstickAxis.y;

                if (Class1.webSetting == WebSetting.AUTOPULL) {
                    input = 1;
                }
                else if (Class1.webSetting == WebSetting.NONE) {
                    input = 0f;
                }

                float totalForce = Class1.pullStrength * input;

                if (joint.connectedBody) {
                    totalForce *= joint.connectedBody.mass;
                }
                else {
                    totalForce *= controllerRig.manager.avatar.massTotal;
                }
                joint.SetPosDrives(totalForce, 1f, Class1.maxForce);

                if (Class1.webHoldSetting == WebHoldSetting.SHORTEN_DISTANCE) {
                    float distance = Vector3.Distance(joint.GetConnectedPoint(), targetHand.transform.position);
                    if (distance < this.distance) {
                        this.distance = distance;
                        joint.SetLinearLimit(distance);
                    }
                }

                if (!IsDoingPose()) {
                    Release();
                }
            }
        }

        private void UpdateGesture() {
            if (Time.time - lastGestureTime <= gestureWindow)
            {
                gesturePressedCount++;

                if (gesturePressedCount >= 1)
                {
                    Shoot();
                }
            }
            else
            {

                gesturePressedCount = 0;
            }

            lastGestureTime = Time.time;
            gestureDebounce = true;
        }

        public void Release() {
            if (joint) {
                GameObject.Destroy(joint);
            }

            webLineRenderer.SetActive(false);

            shot = false;
        }

        private bool IsDoingPose() {
            if (Class1.inputSetting == InputSetting.DOUBLE_TRIGGER) {
                if (targetController.isBelowGripThreshold)
                {

                    if (targetController._primaryAxis >= 0.85f)
                    {
                        return true;
                    }
                }
            }
            else if (Class1.inputSetting == InputSetting.DOUBLE_GRIP) {
                if (targetController.isBelowGripThreshold)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
