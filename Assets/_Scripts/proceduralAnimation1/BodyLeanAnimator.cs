using UnityEngine;

[RequireComponent(typeof(Animator))]
public class BodyLeanAnimator : MonoBehaviour
{
    [Header("Configurações Gerais")]
    public Transform hipsBone; // quadril
    public Transform spineBone; // tronco
    public Transform chestBone; // parte superior do peito
    public Transform headBone; // cabeça (opcional)
    public float leanAmount = 10f; // quanto o corpo inclina
    public float rotationFollow = 0.2f; // suavidade de rotação
    public float bodyTiltSmooth = 5f; // suavidade da inclinação

    private Animator anim;
    private Vector3 lastPos;
    private Vector3 moveDirSmoothed;

    void Start()
    {
        anim = GetComponent<Animator>();
        lastPos = transform.position;

        if (!hipsBone)
            hipsBone = anim.GetBoneTransform(HumanBodyBones.Hips);
        if (!spineBone)
            spineBone = anim.GetBoneTransform(HumanBodyBones.Spine);
        if (!chestBone)
            chestBone = anim.GetBoneTransform(HumanBodyBones.Chest);
        if (!headBone)
            headBone = anim.GetBoneTransform(HumanBodyBones.Head);
    }

    void LateUpdate()
    {
        Vector3 velocity = (transform.position - lastPos) / Time.deltaTime;
        Vector3 localVel = transform.InverseTransformDirection(velocity);
        lastPos = transform.position;

        // Suaviza direção de movimento
        moveDirSmoothed = Vector3.Lerp(moveDirSmoothed, localVel, Time.deltaTime * bodyTiltSmooth);

        // Inclina corpo conforme direção lateral e frontal
        float sideTilt = -moveDirSmoothed.x * leanAmount;
        float forwardTilt = -moveDirSmoothed.z * leanAmount * 0.5f;

        // Aplica rotação gradual no tronco e peito
        if (spineBone)
        {
            Quaternion spineRot = Quaternion.Euler(forwardTilt, 0, sideTilt);
            spineBone.localRotation *= Quaternion.Slerp(Quaternion.identity, spineRot, rotationFollow);
        }

        if (chestBone)
        {
            Quaternion chestRot = Quaternion.Euler(forwardTilt * -1.5f, 0, sideTilt * -1.5f);
            chestBone.localRotation *= Quaternion.Slerp(Quaternion.identity, chestRot, rotationFollow * 1.5f);
        }
    }
}
