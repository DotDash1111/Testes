using UnityEngine;

[RequireComponent(typeof(Animator))]
public class BodyLookIK : MonoBehaviour
{
    [Header("Look Target")]
    public Transform target;

    [Header("IK Weights")]
    [Range(0f, 1f)] public float lookWeight = 1f;
    [Range(0f, 1f)] public float bodyWeight = 0.25f;
    [Range(0f, 1f)] public float headWeight = 1f;
    [Range(0f, 1f)] public float eyesWeight = 0.8f;

    [Header("Limits")]
    [Range(0f, 90f)] public float maxYaw = 60f;
    [Range(0f, 60f)] public float maxPitch = 40f;

    [Header("Smoothing")]
    public float weightSmooth = 6f;

    [Header("Auto Body Turn")]
    public bool rotateBodyIfNeeded = true;
    [Range(0f, 180f)] public float turnThreshold = 70f;
    public float bodyTurnSpeed = 4f;

    Animator anim;
    float currentWeight;

    Transform root; // personagem (pai do visual)

    void Awake()
    {
        anim = GetComponent<Animator>();
        root = transform.parent;
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (!anim || target == null || !anim.isHuman)
        {
            anim.SetLookAtWeight(0f);
            return;
        }

        Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
        if (head == null)
        {
            anim.SetLookAtWeight(0f);
            return;
        }

        Vector3 dir = target.position - head.position;

        // Converte para espaço local do corpo
        Vector3 localDir = root
            ? root.InverseTransformDirection(dir.normalized)
            : transform.InverseTransformDirection(dir.normalized);

        float yaw = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
        float pitch = Mathf.Asin(localDir.y) * Mathf.Rad2Deg;

        yaw = Mathf.Clamp(yaw, -maxYaw, maxYaw);
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

        Vector3 finalDir =
            (root ? root : transform)
            .TransformDirection(Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward);

        currentWeight = Mathf.Lerp(
            currentWeight,
            lookWeight,
            Time.deltaTime * weightSmooth
        );

        anim.SetLookAtWeight(
            currentWeight,
            bodyWeight,
            headWeight,
            eyesWeight,
            0.7f
        );

        anim.SetLookAtPosition(head.position + finalDir * 10f);

        if (rotateBodyIfNeeded && root)
            HandleBodyRotation(dir);
    }

    void HandleBodyRotation(Vector3 worldDir)
    {
        Vector3 flatDir = Vector3.ProjectOnPlane(worldDir, Vector3.up);
        float angle = Vector3.Angle(root.forward, flatDir);

        if (angle < turnThreshold)
            return;

        Quaternion targetRot = Quaternion.LookRotation(flatDir, Vector3.up);
        root.rotation = Quaternion.Slerp(
            root.rotation,
            targetRot,
            Time.deltaTime * bodyTurnSpeed
        );
    }
}
