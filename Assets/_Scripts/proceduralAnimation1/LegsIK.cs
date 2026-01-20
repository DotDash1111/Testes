using UnityEngine;

[RequireComponent(typeof(Animator))]
public class LegsIK : MonoBehaviour
{
    [Header("IK Settings")]
    [Range(0, 1f)] public float ikWeight = 1f;
    public LayerMask groundLayer;
    public float raycastDistance = 1.5f;
    public float footOffset = 0.02f;
    public float pelvisOffset = 0.1f;
    public float pelvisAdjustSpeed = 0.15f;

    [Header("Foot Smoothing")]
    public float footPositionSmooth = 8f;
    public float footRotationSmooth = 8f;

    [Header("Step Settings")]
    public bool enableSteps = true;
    public float stepHeight = 0.1f;
    public float stepDistance = 0.2f;
    public float stepSpeed = 3f;

    [Header("Arm Sway Settings")]
    [Range(0f, 1f)] public float armIKWeight = 0.25f;
    public float armSwayAmplitude = 0.04f;
    public float armSwaySpeed = 3.5f;
    public float armFollowSmooth = 6f;

    [Header("Fine Alignment")]
    public float footForwardOffset = 0.0f;
    public Vector3 armBaseOffset = new Vector3(0f, 0f, 0.05f);
    public Vector3 armRotationOffset = Vector3.zero;

    [Header("Manual Hand Controls")]
    public Vector3 leftHandOffset = Vector3.zero;
    public Vector3 leftHandRotationOffset = Vector3.zero;
    public Vector3 rightHandOffset = Vector3.zero;
    public Vector3 rightHandRotationOffset = Vector3.zero;

    [Header("Spine Control")]
    [Tooltip("Position offset for the upper body (local to hips)")]
    public Vector3 spinePositionOffset = Vector3.zero;

    [Tooltip("Rotation offset (Euler) applied to the spine or chest")]
    public Vector3 spineRotationOffset = Vector3.zero;

    [Range(0f, 1f)] public float spineFollowSmooth = 8f;

    private Animator anim;

    private Vector3 leftFootPos, rightFootPos;
    private Vector3 leftFootIKPos, rightFootIKPos;
    private Quaternion leftFootRot, rightFootRot;
    private Quaternion leftFootIKRot, rightFootIKRot;

    private Vector3 lastBodyPos;
    private bool leftStepActive;
    private bool rightStepActive;
    private float leftStepProgress;
    private float rightStepProgress;
    private float currentPelvisOffset;
    private bool isGrounded;

    private Vector3 leftHandIKPos, rightHandIKPos;
    private Quaternion leftHandIKRot, rightHandIKRot;
    private Vector3 velocity;

    private Quaternion spineTargetRot;
    private Vector3 spineTargetPos;

    void Start()
    {
        anim = GetComponent<Animator>();
        anim.updateMode = AnimatorUpdateMode.Normal;
        anim.applyRootMotion = false;
        lastBodyPos = transform.position;

        // Pés
        var leftFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
        var rightFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot);
        leftFootIKPos = leftFoot ? leftFoot.position : transform.position;
        rightFootIKPos = rightFoot ? rightFoot.position : transform.position;
        leftFootIKRot = leftFoot ? leftFoot.rotation : Quaternion.identity;
        rightFootIKRot = rightFoot ? rightFoot.rotation : Quaternion.identity;

        // Mãos
        var leftHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
        var rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        leftHandIKPos = leftHand ? leftHand.position : transform.position;
        rightHandIKPos = rightHand ? rightHand.position : transform.position;
        leftHandIKRot = leftHand ? leftHand.rotation : Quaternion.identity;
        rightHandIKRot = rightHand ? rightHand.rotation : Quaternion.identity;
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (!anim) return;

        CheckGrounded();

        if (isGrounded)
        {
            UpdateFootTarget(HumanBodyBones.LeftFoot, ref leftFootPos, ref leftFootRot);
            UpdateFootTarget(HumanBodyBones.RightFoot, ref rightFootPos, ref rightFootRot);

            if (enableSteps)
                HandleSteps();

            SmoothFootMovement();
            AdjustPelvisOffset();

            ApplyFootIK(AvatarIKGoal.LeftFoot, leftFootIKPos, leftFootIKRot);
            ApplyFootIK(AvatarIKGoal.RightFoot, rightFootIKPos, rightFootIKRot);
        }
        else
        {
            anim.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0);
            anim.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0);
            anim.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0);
            anim.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0);
        }

        HandleSpineOffset();
        HandleArmMovement();

        lastBodyPos = transform.position;
    }

    void CheckGrounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.3f;
        isGrounded = Physics.Raycast(origin, Vector3.down, out _, raycastDistance, groundLayer);
    }

    void UpdateFootTarget(HumanBodyBones footBone, ref Vector3 posIK, ref Quaternion rotIK)
    {
        Transform foot = anim.GetBoneTransform(footBone);
        if (!foot) return;

        Vector3 origin = foot.position + Vector3.up * 0.3f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, raycastDistance, groundLayer))
        {
            Vector3 projectedForward = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
            posIK = hit.point + Vector3.up * footOffset + projectedForward * footForwardOffset;
            rotIK = Quaternion.LookRotation(projectedForward, hit.normal);
        }
        else
        {
            posIK = foot.position;
            rotIK = foot.rotation;
        }
    }

    void HandleSteps()
    {
        Vector3 moveDelta = transform.position - lastBodyPos;
        Vector3 localMove = transform.InverseTransformDirection(moveDelta);
        float moveMagnitude = new Vector3(localMove.x, 0, localMove.z).magnitude;

        if (moveMagnitude > 0.001f)
        {
            if (!leftStepActive && !rightStepActive)
            {
                if (Vector3.Distance(leftFootIKPos, leftFootPos) > stepDistance)
                {
                    leftStepActive = true;
                    leftStepProgress = 0f;
                }
                else if (Vector3.Distance(rightFootIKPos, rightFootPos) > stepDistance)
                {
                    rightStepActive = true;
                    rightStepProgress = 0f;
                }
            }
        }

        if (leftStepActive)
            SimulateStep(ref leftFootIKPos, leftFootPos, ref leftStepProgress, ref leftStepActive);
        if (rightStepActive)
            SimulateStep(ref rightFootIKPos, rightFootPos, ref rightStepProgress, ref rightStepActive);
    }

    void SimulateStep(ref Vector3 currentFoot, Vector3 targetFoot, ref float progress, ref bool stepActive)
    {
        progress += Time.deltaTime * stepSpeed;
        Vector3 startPos = currentFoot;
        Vector3 endPos = targetFoot;
        float heightOffset = Mathf.Sin(progress * Mathf.PI) * stepHeight;
        currentFoot = Vector3.Lerp(startPos, endPos, progress);
        currentFoot.y += heightOffset;

        if (progress >= 1f)
        {
            currentFoot = endPos;
            stepActive = false;
        }
    }

    void SmoothFootMovement()
    {
        leftFootIKPos = Vector3.Lerp(leftFootIKPos, leftFootPos, Time.deltaTime * footPositionSmooth);
        rightFootIKPos = Vector3.Lerp(rightFootIKPos, rightFootPos, Time.deltaTime * footPositionSmooth);
        leftFootIKRot = Quaternion.Slerp(leftFootIKRot, leftFootRot, Time.deltaTime * footRotationSmooth);
        rightFootIKRot = Quaternion.Slerp(rightFootIKRot, rightFootRot, Time.deltaTime * footRotationSmooth);
    }

    void AdjustPelvisOffset()
    {
        float leftY = leftFootPos.y;
        float rightY = rightFootPos.y;
        float targetPelvisY = Mathf.Min(leftY, rightY) + pelvisOffset;

        float pelvisDelta = targetPelvisY - transform.position.y;
        currentPelvisOffset = Mathf.Lerp(currentPelvisOffset, pelvisDelta, Time.deltaTime * pelvisAdjustSpeed);

        Vector3 bodyPos = anim.bodyPosition;
        bodyPos.y += currentPelvisOffset;
        anim.bodyPosition = bodyPos;
    }

    void HandleSpineOffset()
    {
        Transform spine = anim.GetBoneTransform(HumanBodyBones.Chest);
        if (!spine) spine = anim.GetBoneTransform(HumanBodyBones.Spine);
        if (!spine) return;

        Vector3 targetPos = spine.localPosition + spinePositionOffset;
        spine.localPosition = Vector3.Lerp(spine.localPosition, targetPos, Time.deltaTime * spineFollowSmooth);

        Quaternion targetRot = Quaternion.Euler(spineRotationOffset);
        spine.localRotation = Quaternion.Slerp(spine.localRotation, spine.localRotation * targetRot, Time.deltaTime * spineFollowSmooth);
    }

    void HandleArmMovement()
    {
        Transform chest = anim.GetBoneTransform(HumanBodyBones.Chest);
        if (!chest) chest = anim.GetBoneTransform(HumanBodyBones.Spine);

        velocity = (transform.position - lastBodyPos) / Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 localVel = transform.InverseTransformDirection(velocity);
        float speed = Mathf.Clamp(localVel.magnitude, 0f, 2f);

        float swayZ = Mathf.Sin(Time.time * armSwaySpeed) * armSwayAmplitude * speed;
        float swayX = Mathf.Cos(Time.time * armSwaySpeed * 0.5f) * armSwayAmplitude * 0.5f * speed;

        Transform leftHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
        Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);

        Vector3 leftLocalOffset = armBaseOffset + new Vector3(-swayX, 0, -swayZ) + leftHandOffset;
        Vector3 rightLocalOffset = armBaseOffset + new Vector3(swayX, 0, swayZ) + rightHandOffset;

        Vector3 leftTarget = chest.TransformPoint(leftLocalOffset);
        Vector3 rightTarget = chest.TransformPoint(rightLocalOffset);

        leftHandIKPos = Vector3.Lerp(leftHandIKPos, leftTarget, Time.deltaTime * armFollowSmooth);
        rightHandIKPos = Vector3.Lerp(rightHandIKPos, rightTarget, Time.deltaTime * armFollowSmooth);

        Quaternion baseRot = Quaternion.Euler(armRotationOffset);
        leftHandIKRot = baseRot * Quaternion.Euler(leftHandRotationOffset);
        rightHandIKRot = baseRot * Quaternion.Euler(rightHandRotationOffset);

        anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, armIKWeight);
        anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, armIKWeight);
        anim.SetIKPosition(AvatarIKGoal.LeftHand, leftHandIKPos);
        anim.SetIKRotation(AvatarIKGoal.LeftHand, leftHandIKRot);

        anim.SetIKPositionWeight(AvatarIKGoal.RightHand, armIKWeight);
        anim.SetIKRotationWeight(AvatarIKGoal.RightHand, armIKWeight);
        anim.SetIKPosition(AvatarIKGoal.RightHand, rightHandIKPos);
        anim.SetIKRotation(AvatarIKGoal.RightHand, rightHandIKRot);
    }

    void ApplyFootIK(AvatarIKGoal foot, Vector3 posIK, Quaternion rotIK)
    {
        anim.SetIKPositionWeight(foot, ikWeight);
        anim.SetIKRotationWeight(foot, ikWeight);
        anim.SetIKPosition(foot, posIK);
        anim.SetIKRotation(foot, rotIK);
    }
}
