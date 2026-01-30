using Il2CppSLZ.Interaction;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Audio;
using Il2CppSLZ.Marrow.Interaction;
using Il2CppSLZ.Marrow.Utilities;
using Il2CppSLZ.Rig;
using Il2CppSLZ.VRMK;
using MelonLoader;
using Spiderman.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Avatar = Il2CppSLZ.VRMK.Avatar;

namespace Spiderman
{
    public class WebShootManager
    {

        public static Action<Vector3, Rigidbody, float, Handedness> onLocalWebAttached;
        public static Action<Handedness> onLocalWebDetached;
        public static Action<Handedness, float> onLocalWebDistanceChanged;
        public static Action<Rigidbody, Vector3> onLocalZippedRigidbody;

        public RigManager rigManager;
        public WebShooter leftShooter;
        public WebShooter rightShooter;

        public BaseController rightController;
        private bool debounce = false;

        public static bool sixDofBind = true;

        private bool localManager = true;

        public List<int> selfColliders = new List<int>();

        public bool playSounds = true;
        public bool showWeb = true;

        public WebShootManager(RigManager manager, bool localManager) {
            this.rigManager = manager;
            this.localManager = localManager;

            OpenControllerRig controllerRig = rigManager.controllerRig.TryCast<OpenControllerRig>();
            leftShooter = new WebShooter(rigManager.physicsRig.leftHand, controllerRig, localManager);
            rightShooter = new WebShooter(rigManager.physicsRig.rightHand, controllerRig, localManager);

            leftShooter.otherShooter = rightShooter;
            rightShooter.otherShooter = leftShooter;

            leftShooter.webShootManager = this;
            rightShooter.webShootManager = this;

            rightController = controllerRig.rightController;

            foreach (var col in manager.GetComponentsInChildren<Collider>()) {
                selfColliders.Add(col.GetInstanceID());
            }
        }

        public WebShooter GetWebShooter(Handedness handedness) {
            if (handedness == Handedness.LEFT) {
                return leftShooter;
            }

            return rightShooter;
        }

        public void Update() {
            if (!rigManager) {
                return;
            }

            leftShooter.Update();
            rightShooter.Update();

            if (!localManager) {
                return;
            }

            if (!debounce)
            {
                if (rightController.GetThumbStickDown())
                {
                    debounce = true;

                    if (sixDofBind) {
                        if (!SpidermanMainClass.sixDofManager.IsCurrentlyFreeRotation())
                        {
                            SpidermanMainClass.sixDofManager.FreeRotation();
                        }
                        else
                        {
                            SpidermanMainClass.sixDofManager.LockRotation();
                        }
                    }
                }
            }
            else {
                if (!rightController.GetThumbStickDown()) {
                    debounce = false;
                }
            }

            if (SpidermanMainClass.auto6Dof) {
                if (Physics.Raycast(rigManager.physicsRig.m_pelvis.transform.position, Vector3.down, out var hit, rigManager.avatar.legLowerLength, 37953))
                {
                    if (!leftShooter.shot && !rightShooter.shot)
                    {
                        if (SpidermanMainClass.sixDofManager.IsCurrentlyFreeRotation())
                        {
                            SpidermanMainClass.sixDofManager.LockRotation();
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
        public GameObject webReticleObject;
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

        RaycastHit nearestHit;
        bool validHit;

        private bool localManager = true;

        Transform head;

        float distance = 99f;

        public WebShootManager webShootManager;

        public WebShooter(Hand hand, OpenControllerRig controllerRig, bool localManager) {
            this.targetHand = hand;
            this.localManager = localManager;
            head = controllerRig.manager.physicsRig.m_head;

            webLineRenderer = GameObject.Instantiate(SpidermanAssets.webLine);
            webLineRenderer.SetActive(false);

            webReticleObject = GameObject.Instantiate(SpidermanAssets.webReticleObject);
            webReticleObject.SetActive(false);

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
        }

        public void Shoot() {
            if (!CanShootWeb())
            {
                return;
            }

            if (validHit) {
                Rigidbody targetBody = nearestHit.collider.attachedRigidbody;
                float distance = nearestHit.distance;
                AttachToPoint(nearestHit.point, targetBody, distance);

                if (SpidermanMainClass.playSounds) {
                    PlaySound();
                }

                webLineRenderer?.SetActive(SpidermanMainClass.showWeb);

                WebShootManager.onLocalWebAttached?.Invoke(joint.connectedAnchor, targetBody, distance, targetHand.handedness);

                if (!SpidermanMainClass.auto6Dof) {
                    return;
                }

                if (nearestHit.point.y > targetHand.transform.position.y) {
                    if (!joint.connectedBody || joint.connectedBody.mass > controllerRig.manager.avatar._massTotal)
                    {
                        SpidermanMainClass.sixDofManager.FreeRotation();
                    }
                }
            }
        }

        public void AttachToPoint(Vector3 point, Rigidbody body, float distance) {
            if (joint) {
                GameObject.Destroy(joint);
            }

            joint = targetHand.gameObject.AddComponent<ConfigurableJoint>();
            joint.SetLinearDrive(5000, 100);
            joint.SetLinearLimit(distance);

            if (body)
            {
                joint.connectedBody = body;
            }
            joint.SetConnectedPoint(point);

            joint.SetMotion(ConfigurableJointMotion.Limited);
            joint.SetRotation(ConfigurableJointMotion.Free);

            joint.anchor = Vector3.zero;

            this.distance = distance;

            shot = true;

            
        }

        public void PlaySound() {
            AudioClip targetClip = SpidermanAssets.webShotHigh;

            if (UnityEngine.Random.Range(0f, 1f) < 0.5f) {
                targetClip = SpidermanAssets.webShotLow;
            }

            float randomPitchMod = UnityEngine.Random.Range(0.8f, 1.2f);
            audioSource.pitch = randomPitchMod;
            audioSource.PlayOneShot(targetClip);
        }

        public void CheckZip() {
            Vector3 direction = lastLocalPosition - targetController.transform.localPosition;
            direction /= Time.deltaTime;
            if (direction.magnitude > 1.5) {
                if (shot)
                {
                    Vector3 toHand = targetHand.transform.position - joint.GetConnectedPoint();
                    Vector3 power = toHand.normalized * direction.magnitude * SpidermanMainClass.zipMultiplier;

                    bool pullToUs = false;

                    Avatar currentAvatar = rigManager.avatar;

                    if (joint.connectedBody && !joint.connectedBody.isKinematic) {
                        if (joint.connectedBody.mass < currentAvatar._massTotal) {
                            pullToUs = true;
                        }
                    }

                    float avatarScale = currentAvatar._height / 1.7f;

                    if (!pullToUs)
                    {
                        Rigidbody targetBody = rigManager.physicsRig.m_pelvis.GetComponent<Rigidbody>();
                        targetBody.AddForce(power * -1 * 20f * avatarScale, ForceMode.Impulse);

                        WebShootManager.onLocalZippedRigidbody?.Invoke(targetBody, power * -1 * 20f * avatarScale);
                    }
                    else {
                        joint.connectedBody.AddForce(power * 2f * avatarScale, ForceMode.Impulse);

                        WebShootManager.onLocalZippedRigidbody?.Invoke(joint.connectedBody, power * 2f * avatarScale);
                    }
                }
            }

            lastLocalPosition = targetController.transform.localPosition;
            
        }

        public void UpdateReticle()
        {
            bool shouldShow = true;

            if (!SpidermanMainClass.showReticle || IsWebShot() || !CanShootWeb())
            {
                shouldShow = false;
            }

            webReticleObject.SetActive(shouldShow);

            if (!shouldShow)
            {
                return;
            }
            if (validHit)
            {
                Transform webReticleTransform = webReticleObject.transform;
                webReticleTransform.position = nearestHit.point + (nearestHit.normal * 0.01f);
                webReticleTransform.LookAt(nearestHit.point + nearestHit.normal, Vector3.up);
            }
            else {
                webReticleObject.SetActive(false);
            }
        }

        private bool LinearCast(Vector3 origin, Vector3 direction, out RaycastHit hit, float distance, int layerMask) {
            var hits = Physics.RaycastAll(origin, direction, distance, layerMask);

            RaycastHit closestHit = new RaycastHit() { 
                point = Vector3.positiveInfinity,
                distance = float.PositiveInfinity
            };

            bool foundAtleastOneValid = false;

            foreach (var hitAvailable in hits) {
                if (webShootManager.selfColliders.Contains(hitAvailable.collider.GetInstanceID())) {
                    continue;
                }

                //if (Vector3.Distance(closestHit.point, origin) > Vector3.Distance(hitAvailable.point, origin)) {
                if (closestHit.distance > hitAvailable.distance) {
                    closestHit = hitAvailable;
                    foundAtleastOneValid = true;
                }
            }

            hit = closestHit;
            return foundAtleastOneValid;
        }

        public void Update()
        {
            if (IsWebShot())
            {
                lineRenderer.SetPosition(0, targetHand.transform.position);
                lineRenderer.SetPosition(1, joint.GetConnectedPoint());
                
            }

            if (!localManager)
            {
                return;
            }

            if (LinearCast(targetHand.transform.position, targetHand.transform.forward, out var info, 300f, 38209))
            {
                validHit = true;
                nearestHit = info;
            }
            else {
                validHit = false;
            }

            UpdateReticle();
            CheckGestureInput();
            CheckZip();

            if (IsWebShot())
            {
                float input = targetController._thumbstickAxis.y;

                if (SpidermanMainClass.webSetting == WebSetting.AUTOPULL)
                {
                    input = 1;
                }
                else if (SpidermanMainClass.webSetting == WebSetting.NONE)
                {
                    input = 0f;
                }

                float totalForce = SpidermanMainClass.pullStrength * input;

                if (joint.connectedBody)
                {
                    totalForce *= joint.connectedBody.mass;
                }
                else
                {
                    totalForce *= controllerRig.manager.avatar.massTotal;
                }
                joint.SetPosDrives(totalForce, 1f, SpidermanMainClass.maxForce);

                if (SpidermanMainClass.webHoldSetting == WebHoldSetting.SHORTEN_DISTANCE)
                {
                    float distance = Vector3.Distance(joint.GetConnectedPoint(), targetHand.transform.position);
                    if (distance < this.distance)
                    {
                        this.distance = distance;
                        joint.SetLinearLimit(distance);

                        WebShootManager.onLocalWebDistanceChanged?.Invoke(targetHand.handedness, distance);
                    }
                }

                if (!IsDoingPose())
                {
                    Release();

                    WebShootManager.onLocalWebDetached?.Invoke(targetHand.handedness);
                }
            }
        }

        private void CheckGestureInput() {
            if (SpidermanMainClass.inputSetting == InputSetting.DOUBLE_TRIGGER)
            {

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
            else if (SpidermanMainClass.inputSetting == InputSetting.DOUBLE_GRIP)
            {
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
        }

        private bool IsWebShot() {
            return shot && joint;
        }

        private bool CanShootWeb()
        {
            return !targetHand.HasAttachedObject() && SpidermanMainClass.enabled;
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
            if (SpidermanMainClass.inputSetting == InputSetting.DOUBLE_TRIGGER) {
                if (targetController.isBelowGripThreshold)
                {

                    if (targetController._primaryAxis >= 0.85f)
                    {
                        return true;
                    }
                }
            }
            else if (SpidermanMainClass.inputSetting == InputSetting.DOUBLE_GRIP) {
                if (targetController.isBelowGripThreshold)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
