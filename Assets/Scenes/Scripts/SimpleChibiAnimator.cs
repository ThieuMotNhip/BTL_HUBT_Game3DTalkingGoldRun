using UnityEngine;

[DisallowMultipleComponent]
public class SimpleChibiAnimator : MonoBehaviour
{
    // Giữ lại các hằng số và biến này để cả 3 file Builder đều gán được không báo lỗi
    public const float SlideHeadPitch = 25f;
    [HideInInspector] public float slideLift = 0.25f;
    [HideInInspector] public float deathLift = 0.35f;

    private enum State { Idle, Run, Jump, Slide, Die }

    [Header("Khớp (tự động tìm theo tên)")]
    public Transform rig;
    public Transform visual;
    public Transform head;
    public Transform body;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftLeg;
    public Transform rightLeg;


    [Header("Chạy")]
    public float runCyclesPerSecond = 2.5f;
    public float legSwing = 45f;
    public float armSwing = 52f;
    public float runLean = 8f;
    public float runBob = 0.06f;

    [Header("Nhảy")]
    public float jumpDuration = 0.65f;
    public float jumpArmRaise = 130f;

    [Header("Trượt")]
    public float slideDuration = 0.8f;
    public float slideAngle = 78f;
    public float slideForwardShift = 0.6f;

    [Header("Thua")]
    public float fallDuration = 0.5f;

    [Header("Chuyển tư thế")]
    public float blendDuration = 0.12f;


    private struct ChibiPose
    {
        public float tilt, height, shift;
        public Vector3 head, body, leftArm, rightArm, leftLeg, rightLeg;

        public static ChibiPose Lerp(ChibiPose a, ChibiPose b, float t)
        {
            return new ChibiPose
            {
                tilt = Mathf.Lerp(a.tilt, b.tilt, t),
                height = Mathf.Lerp(a.height, b.height, t),
                shift = Mathf.Lerp(a.shift, b.shift, t),
                head = Vector3.Lerp(a.head, b.head, t),
                body = Vector3.Lerp(a.body, b.body, t),
                leftArm = Vector3.Lerp(a.leftArm, b.leftArm, t),
                rightArm = Vector3.Lerp(a.rightArm, b.rightArm, t),
                leftLeg = Vector3.Lerp(a.leftLeg, b.leftLeg, t),
                rightLeg = Vector3.Lerp(a.rightLeg, b.rightLeg, t)
            };
        }
    }

    private Vector3 rigRestPos;
    private Quaternion rigRestRot, headRest, bodyRest, leftArmRest, rightArmRest, leftLegRest, rightLegRest;

    private State state = State.Idle;
    private bool isRunning;
    private bool initialized;
    private float stateTime;
    private float runPhase;
    private float backDepth;
    private ChibiPose currentPose;
    private ChibiPose blendFrom;

    public void SetRunning(bool running)
    {
        isRunning = running;
        if (state == State.Idle || state == State.Run)
        {
            ChangeState(isRunning ? State.Run : State.Idle);
        }
    }

    public void TriggerJump()
    {
        if (state == State.Die || state == State.Jump) return;
        ChangeState(State.Jump);
    }

    public void TriggerSlide()
    {
        if (state == State.Die || state == State.Slide) return;
        ChangeState(State.Slide);
    }

    public void TriggerDie()
    {
        if (state == State.Die) return;
        isRunning = false;
        ChangeState(State.Die);
    }

    private void Awake()
    {
        if (head == null) head = FindDeep(transform, "Head");
        if (body == null) body = FindDeep(transform, "Body");
        if (leftArm == null) leftArm = FindDeep(transform, "LeftArm");
        if (rightArm == null) rightArm = FindDeep(transform, "RightArm");
        if (leftLeg == null) leftLeg = FindDeep(transform, "LeftLeg");
        if (rightLeg == null) rightLeg = FindDeep(transform, "RightLeg");
        // Tự động nhận diện node "Rig" (File 1), "Visual" (File 2), hoặc tự tạo pivot (File 3)
        if (rig == null) rig = visual;
        if (rig == null) rig = transform.Find("Rig");
        if (rig == null) rig = transform.Find("Visual");

        if (!head || !body || !leftArm || !rightArm || !leftLeg || !rightLeg)
        {
            Debug.LogError($"[SimpleChibiAnimator] '{name}' thiếu một trong 6 khớp cơ bản.", this);
            enabled = false;
            return;
        }

        // Tự động nhận diện node "Rig" (File 1), "Visual" (File 2), hoặc tự tạo pivot (File 3)
        if (rig == null) rig = transform.Find("Rig");
        if (rig == null) rig = transform.Find("Visual");
        if (rig == null)
        {
            rig = new GameObject("VisualPivot").transform;
            rig.SetParent(transform, false);
            foreach (Transform j in new[] { head, body, leftArm, rightArm, leftLeg, rightLeg })
            {
                j.SetParent(rig, true);
            }
        }

        backDepth = MeasureBackDepth();
        rigRestPos = rig.localPosition;
        rigRestRot = rig.localRotation;
        headRest = head.localRotation;
        bodyRest = body.localRotation;
        leftArmRest = leftArm.localRotation;
        rightArmRest = rightArm.localRotation;
        leftLegRest = leftLeg.localRotation;
        rightLegRest = rightLeg.localRotation;

        initialized = true;
    }

    private void OnEnable()
    {
        if (!initialized) return;
        state = isRunning ? State.Run : State.Idle;
        stateTime = 0f;
        runPhase = 0f;
        currentPose = default;
        blendFrom = default;
        ApplyPose(currentPose);
    }

    private void Update()
    {
        if (!initialized) return;

        float dt = state == State.Die ? Time.unscaledDeltaTime : Time.deltaTime;
        stateTime += dt;

        if (state == State.Jump && stateTime >= jumpDuration) ChangeState(isRunning ? State.Run : State.Idle);
        else if (state == State.Slide && stateTime >= slideDuration) ChangeState(isRunning ? State.Run : State.Idle);

        if (state == State.Run)
        {
            runPhase = Mathf.Repeat(runPhase + dt * runCyclesPerSecond * Mathf.PI * 2f, Mathf.PI * 2f);
        }

        ChibiPose target = Evaluate();
        float weight = Mathf.SmoothStep(0f, 1f, stateTime / blendDuration);
        currentPose = ChibiPose.Lerp(blendFrom, target, weight);

        if (state == State.Die)
        {
            float t = Mathf.Clamp01(stateTime / fallDuration);
            currentPose.tilt = Mathf.Lerp(blendFrom.tilt, -90f, t * t);
        }

        ApplyPose(currentPose);
    }

    private void ChangeState(State next)
    {
        if (next == state) return;
        blendFrom = currentPose;
        state = next;
        stateTime = 0f;
    }

    private ChibiPose Evaluate()
    {
        switch (state)
        {
            case State.Run:
                float swing = Mathf.Sin(runPhase);
                float bounce = Mathf.Abs(Mathf.Cos(runPhase));
                return new ChibiPose
                {
                    tilt = runLean,
                    height = bounce * runBob,
                    head = new Vector3(-runLean * 0.6f + bounce * 3f, 0f, swing * 2f),
                    body = new Vector3(0f, swing * 8f, 0f),
                    leftArm = new Vector3(swing * armSwing, 0f, -6f),
                    rightArm = new Vector3(-swing * armSwing, 0f, 6f),
                    leftLeg = new Vector3(-swing * legSwing, 0f, 0f),
                    rightLeg = new Vector3(swing * legSwing, 0f, 0f)
                };
            case State.Jump:
                return new ChibiPose
                {
                    tilt = 4f,
                    head = new Vector3(-8f, 0f, 0f),
                    leftArm = new Vector3(0f, 0f, -jumpArmRaise),
                    rightArm = new Vector3(0f, 0f, jumpArmRaise),
                    leftLeg = new Vector3(-35f, 0f, 0f),
                    rightLeg = new Vector3(20f, 0f, 0f)
                };
            case State.Slide:
                return new ChibiPose
                {
                    tilt = -slideAngle,
                    shift = slideForwardShift,
                    head = new Vector3(20f, 0f, 0f),
                    leftArm = new Vector3(0f, 0f, -45f),
                    rightArm = new Vector3(0f, 0f, 45f),
                    leftLeg = new Vector3(-12f, 0f, 0f),
                    rightLeg = Vector3.zero
                };
            case State.Die:
                return new ChibiPose
                {
                    head = new Vector3(8f, 0f, 12f),
                    leftArm = new Vector3(-20f, 0f, -95f),
                    rightArm = new Vector3(-20f, 0f, 95f),
                    leftLeg = new Vector3(-25f, 0f, -12f),
                    rightLeg = new Vector3(-10f, 0f, 12f)
                };
            default:
                float breath = Mathf.Sin(Time.time * 2.5f);
                return new ChibiPose
                {
                    head = new Vector3(breath * 1.5f, 0f, 0f),
                    leftArm = new Vector3(0f, 0f, -breath * 3f),
                    rightArm = new Vector3(0f, 0f, breath * 3f)
                };
        }
    }

    private void ApplyPose(ChibiPose pose)
    {
        float backward = Mathf.Max(0f, -Mathf.Sin(pose.tilt * Mathf.Deg2Rad));
        rig.localPosition = rigRestPos + new Vector3(0f, pose.height + backDepth * backward, pose.shift);
        rig.localRotation = rigRestRot * Quaternion.Euler(pose.tilt, 0f, 0f);

        head.localRotation = headRest * Quaternion.Euler(pose.head);
        body.localRotation = bodyRest * Quaternion.Euler(pose.body);
        leftArm.localRotation = leftArmRest * Quaternion.Euler(pose.leftArm);
        rightArm.localRotation = rightArmRest * Quaternion.Euler(pose.rightArm);
        leftLeg.localRotation = leftLegRest * Quaternion.Euler(pose.leftLeg);
        rightLeg.localRotation = rightLegRest * Quaternion.Euler(pose.rightLeg);
    }

    private float MeasureBackDepth()
    {
        float minZ = 0f;
        foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null) continue;
            Bounds bounds = filter.sharedMesh.bounds;
            Matrix4x4 toRoot = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 sign = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                minZ = Mathf.Min(minZ, toRoot.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, sign)).z);
            }
        }
        return Mathf.Max(0.25f, -minZ);
    }
    private static Transform FindDeep(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            Transform found = FindDeep(child, childName);
            if (found != null) return found;
        }
        return null;
    }
}