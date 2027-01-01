using System;
using UnityEngine;

// Левая рука соседа держит кружку какао. Правая остаётся за анимациями, а в катсцене ею управляет CookieEnding.
[DefaultExecutionOrder(100)]
public class CocoaHolder : MonoBehaviour
{
    [Serializable]
    public class Arm
    {
        public Transform upperPivot, upper, forePivot, fore, hand;
        public Transform[] fingers;
        public Vector3 fingerCurl;
        public Transform[] thumb;
        public Vector3 thumbCurl;
    }

    public Arm left = new Arm();
    public Arm right = new Arm();
    public Transform mug;
    public Vector3 handTarget = new Vector3(-0.17f, 1.13f, 0.40f);
    public Vector3 elbowHint = new Vector3(-0.6f, -0.8f, -0.1f);
    public Vector3 fingerDirection = new Vector3(0.75f, 0.05f, 0.65f);
    public Vector3 mugOffset;
    // На точках патруля (сон, телевизор) игра прячет тело соседа, вместе с ним прячем и новую одежду.
    public Renderer body;
    public GameObject[] outfit;

    [NonSerialized] public bool punch;
    [NonSerialized] public Vector3 punchTarget;
    [NonSerialized] public float punchWeight;

    private Transform[] touched;
    private Vector3[] positions;
    private Quaternion[] rotations;
    private bool saved;

    private void Awake()
    {
        var list = new System.Collections.Generic.List<Transform>();
        foreach (Arm a in new[] { left, right })
        {
            list.Add(a.upperPivot); list.Add(a.forePivot); list.Add(a.hand);
            list.AddRange(a.fingers);
            list.AddRange(a.thumb);
        }
        touched = list.ToArray();
        positions = new Vector3[touched.Length];
        rotations = new Quaternion[touched.Length];
    }

    // Возвращаем кости на место до аниматора, иначе повороты копились бы от кадра к кадру.
    private void Update()
    {
        if (!saved) return;
        for (int i = 0; i < touched.Length; i++)
        {
            touched[i].localPosition = positions[i];
            touched[i].localRotation = rotations[i];
        }
    }

    private void LateUpdate()
    {
        if (body != null)
            foreach (GameObject part in outfit)
                if (part.activeSelf != body.enabled) part.SetActive(body.enabled);

        for (int i = 0; i < touched.Length; i++)
        {
            positions[i] = touched[i].localPosition;
            rotations[i] = touched[i].localRotation;
        }
        saved = true;
        Pose();
    }

    public void Pose()
    {
        Solve(left, transform.TransformPoint(handTarget), transform.TransformDirection(elbowHint));
        left.hand.rotation = Quaternion.LookRotation(transform.up, transform.TransformDirection(fingerDirection));
        Curl(left);
        mug.position = left.hand.TransformPoint(mugOffset);
        mug.rotation = transform.rotation;

        if (!punch) return;
        Solve(right, Vector3.Lerp(right.hand.position, punchTarget, punchWeight), transform.TransformDirection(new Vector3(0.9f, -0.3f, -0.2f)));
        Curl(right);
    }

    private static void Curl(Arm arm)
    {
        foreach (Transform f in arm.fingers)
            f.localRotation = Quaternion.Euler(arm.fingerCurl);
        foreach (Transform t in arm.thumb)
            t.localRotation *= Quaternion.Euler(arm.thumbCurl);
    }

    private static void Solve(Arm arm, Vector3 target, Vector3 pole)
    {
        Vector3 a = arm.upper.position;
        float ab = Vector3.Distance(a, arm.fore.position);
        float bc = Vector3.Distance(arm.fore.position, arm.hand.position);
        Vector3 to = target - a;
        float d = Mathf.Clamp(to.magnitude, Mathf.Abs(ab - bc) + 0.01f, ab + bc - 0.01f);
        Vector3 dir = to.normalized;
        Vector3 side = Vector3.ProjectOnPlane(pole, dir).normalized;
        float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2f * ab * d), -1f, 1f);
        Vector3 elbow = a + (dir * cos + side * Mathf.Sqrt(1f - cos * cos)) * ab;
        RotateAround(arm.upperPivot, a, Quaternion.FromToRotation(arm.fore.position - a, elbow - a));
        Vector3 b = arm.fore.position;
        RotateAround(arm.forePivot, b, Quaternion.FromToRotation(arm.hand.position - b, a + dir * d - b));
    }

    private static void RotateAround(Transform t, Vector3 point, Quaternion q)
    {
        t.position = point + q * (t.position - point);
        t.rotation = q * t.rotation;
    }
}
