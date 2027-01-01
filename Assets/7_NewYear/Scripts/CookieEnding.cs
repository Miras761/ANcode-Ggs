using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Концовка: игрок съедает печенье в тайной комнате, сзади появляется сосед, удар и титры.
public class CookieEnding : MonoBehaviour, IInteractable
{
    public Transform cookie;
    public GameObject hint;
    public Transform cameraSpot;
    public Transform neighborSpot;
    public Font font;
    public Sprite cookieSprite;
    public AudioClip crunch, step, sting, hit, music;
    public string menuScene = "mainmenu";
    [TextArea(4, 30)] public string credits;

    public bool Started { get; private set; }
    public string Stage { get; private set; } = "";

    // Печенье можно съесть только внутри тайной комнаты, а не через стену.
    public Bounds room;
    private Collider zone;
    private Transform player;

    private void Awake()
    {
        zone = GetComponent<Collider>();
        zone.enabled = false;
    }

    private void Update()
    {
        if (player == null)
        {
            FP_Controller found = FindObjectOfType<FP_Controller>();
            if (found == null) return;
            player = found.transform;
        }
        zone.enabled = !Started && room.Contains(player.position);
    }

    private AudioSource sfx, song;
    private Transform cam;
    private RectTransform canvas;
    private Image black, white;
    private Text subtitle;

    public string GetInteractText() => "Съесть печенье";

    public void Interact(GameObject caller)
    {
        if (Started) return;
        Started = true;
        StartCoroutine(Play());
    }

    private IEnumerator Play()
    {
        Prepare();
        Stage = "eat";
        Vector3 camPos = cam.position; Quaternion camRot = cam.rotation;
        Quaternion toCookie = Quaternion.LookRotation(cookie.position - cameraSpot.position);
        yield return Run(0.7f, t => { cam.position = Vector3.Lerp(camPos, cameraSpot.position, t); cam.rotation = Quaternion.Slerp(camRot, toCookie, t); });

        Vector3 from = cookie.position; Quaternion fromRot = cookie.rotation; Vector3 size = cookie.localScale;
        Vector3 mouth = cam.position + cam.forward * 0.34f - cam.up * 0.10f;
        Quaternion face = Quaternion.LookRotation(cam.up, -cam.forward);
        yield return Run(0.6f, t => { cookie.position = Vector3.Lerp(from, mouth, t); cookie.rotation = Quaternion.Slerp(fromRot, face, t); });
        for (int bite = 1; bite <= 3; bite++)
        {
            sfx.PlayOneShot(crunch, 0.9f);
            float a = 1f - (bite - 1) / 3f, b = 1f - bite / 3f;
            yield return Run(0.18f, t => cookie.localScale = size * Mathf.Lerp(a, b, t));
            yield return new WaitForSeconds(0.38f);
        }
        cookie.gameObject.SetActive(false);
        subtitle.text = "Ммм... вкусно!";
        yield return new WaitForSeconds(1.1f);
        subtitle.text = "";

        Stage = "behind";
        Transform neighbor = PlaceNeighbor(out CocoaHolder holder);
        for (int i = 0; i < 4; i++)
        {
            sfx.PlayOneShot(step, 0.45f + 0.18f * i);
            yield return new WaitForSeconds(0.52f);
        }
        yield return new WaitForSeconds(0.45f);

        Vector3 head = neighbor.position + Vector3.up * 1.62f;
        Quaternion start = cam.rotation, back = Quaternion.LookRotation(head - cam.position);
        sfx.PlayOneShot(sting, 0.75f);
        yield return Run(0.95f, t => cam.rotation = Quaternion.Slerp(start, back, t));
        Stage = "face";
        subtitle.text = "— ЭТО. МОЁ. ПЕЧЕНЬЕ!";
        Vector3 near = cam.position + (head - cam.position).normalized * 0.16f, stand = cam.position;
        yield return Run(1.9f, t => cam.position = Vector3.Lerp(stand, near, t));

        Stage = "punch";
        Vector3 raised = neighbor.TransformPoint(new Vector3(0.40f, 1.86f, 0.10f));
        if (holder != null) { holder.punch = true; holder.punchTarget = raised; }
        yield return Run(0.55f, t => { if (holder != null) holder.punchWeight = t; });
        yield return new WaitForSeconds(0.22f);
        Vector3 impact = cam.position + cam.forward * 0.22f - cam.up * 0.03f;
        yield return Run(0.13f, t => { if (holder != null) holder.punchTarget = Vector3.Lerp(raised, impact, t); });

        Stage = "hit";
        subtitle.text = "";
        sfx.PlayOneShot(hit, 1f);
        white.color = new Color(1f, 1f, 1f, 0.9f);
        Vector3 up = cam.position; Quaternion upRot = cam.rotation;
        Vector3 floor = up - neighbor.forward * -0.35f; floor.y = neighbor.position.y + 0.28f;
        Quaternion lying = Quaternion.LookRotation(head - floor) * Quaternion.Euler(0f, 0f, 38f);
        yield return Run(0.75f, t =>
        {
            float shake = (1f - t) * 0.05f;
            cam.position = Vector3.Lerp(up, floor, t * t) + Random.insideUnitSphere * shake;
            cam.rotation = Quaternion.Slerp(upRot, lying, t * t);
            white.color = new Color(1f, 1f, 1f, 0.9f * (1f - t));
            if (holder != null) holder.punchWeight = 1f - t;
        });
        white.color = Color.clear;
        if (holder != null) holder.punch = false;
        yield return new WaitForSeconds(0.9f);
        yield return Run(1.6f, t => black.color = new Color(0f, 0f, 0f, t));
        yield return Titles();
    }

    private IEnumerator Titles()
    {
        Stage = "titles";
        // У дома соседа играет тот же Jingle Bells, в титрах он должен звучать один раз.
        foreach (AudioSource a in FindObjectsOfType<AudioSource>())
            if (a != song && a != sfx) a.Stop();
        song.clip = music; song.volume = 0.7f; song.Play();
        yield return new WaitForSeconds(0.6f);
        Text line = MakeText("Сосед, оказывается,\nпрятал от вас...", 46, new Vector2(0f, 60f), new Vector2(1100f, 200f));
        yield return Fade(line, 0f, 1f, 0.9f);
        yield return new WaitForSeconds(1.9f);
        Text big = MakeText("ПЕЧЕНЬЕ!", 96, new Vector2(0f, -190f), new Vector2(1100f, 160f));
        big.color = new Color(1f, 0.78f, 0.35f);
        Image pic = MakeImage(cookieSprite, new Vector2(0f, -30f), new Vector2(170f, 170f));
        line.rectTransform.anchoredPosition = new Vector2(0f, 170f);
        yield return Run(0.35f, t => big.transform.localScale = pic.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, t));
        Stage = "cookie title";
        yield return Run(3.4f, t => pic.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 20f) * 10f));
        yield return Run(0.7f, t => { SetAlpha(line, 1f - t); SetAlpha(big, 1f - t); SetAlpha(pic, 1f - t); });

        Stage = "credits";
        Text roll = MakeText(credits, 34, Vector2.zero, new Vector2(1100f, 100f));
        roll.verticalOverflow = VerticalWrapMode.Overflow;
        roll.alignment = TextAnchor.UpperCenter;
        roll.rectTransform.pivot = new Vector2(0.5f, 1f);
        float height = roll.preferredHeight, seconds = Mathf.Max(12f, (height + 720f) / 62f);
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            roll.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-360f, height + 360f, t / seconds));
            if (t > 2f && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))) break;
            yield return null;
        }
        float volume = song.volume;
        yield return Run(1f, t => song.volume = volume * (1f - t));
        Stage = "menu";
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(menuScene);
    }

    private void Prepare()
    {
        if (hint != null) hint.SetActive(false);
        FP_Controller controller = FindObjectOfType<FP_Controller>();
        if (controller != null) controller.canControl = false;
        if (PlayerItemHandler.inst != null) PlayerItemHandler.inst.enabled = false;
        foreach (Canvas c in FindObjectsOfType<Canvas>())
            if (c.gameObject.scene == gameObject.scene) c.enabled = false;

        // У игрока две камеры с тегом MainCamera: обзор (depth 0) и руки (depth 1). Нужен обзор.
        Camera main = null;
        foreach (Camera c in Camera.allCameras)
            if (c.CompareTag("MainCamera") && (main == null || c.depth < main.depth)) main = c;
        foreach (AudioListener ear in FindObjectsOfType<AudioListener>()) ear.enabled = false;
        GameObject go = new GameObject("EndingCamera", typeof(Camera), typeof(AudioListener));
        cam = go.transform;
        go.tag = "MainCamera";
        Camera own = go.GetComponent<Camera>();
        if (main != null)
        {
            cam.SetPositionAndRotation(main.transform.position, main.transform.rotation);
            own.CopyFrom(main);
            foreach (Camera c in main.GetComponentsInChildren<Camera>()) c.enabled = false;
        }
        own.nearClipPlane = 0.03f;
        sfx = go.AddComponent<AudioSource>();
        song = go.AddComponent<AudioSource>();
        song.loop = true;

        GameObject ui = new GameObject("EndingCanvas", typeof(Canvas), typeof(CanvasScaler));
        ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        ui.GetComponent<Canvas>().sortingOrder = 5000;
        CanvasScaler scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 1f;
        canvas = (RectTransform)ui.transform;
        black = MakeImage(null, Vector2.zero, new Vector2(4000f, 3000f)); black.color = Color.clear;
        white = MakeImage(null, Vector2.zero, new Vector2(4000f, 3000f)); white.color = Color.clear;
        subtitle = MakeText("", 40, new Vector2(0f, -270f), new Vector2(1200f, 90f));
        subtitle.gameObject.AddComponent<UnityEngine.UI.Outline>().effectDistance = new Vector2(2f, -2f);
    }

    private Transform PlaceNeighbor(out CocoaHolder holder)
    {
        node_AIMovement ai = FindObjectOfType<node_AIMovement>();
        ai.StopHunt(99999f, true);
        ai.enabled = false;
        foreach (SkinnedMeshRenderer r in ai.GetComponentsInChildren<SkinnedMeshRenderer>()) r.enabled = true;
        foreach (AudioSource a in ai.GetComponentsInChildren<AudioSource>()) a.Stop();
        foreach (Collider c in ai.GetComponentsInChildren<Collider>()) c.enabled = false;
        NavMeshAgent agent = ai.GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;
        Rigidbody body = ai.GetComponent<Rigidbody>();
        if (body != null) body.isKinematic = true;
        ai.transform.SetPositionAndRotation(neighborSpot.position, neighborSpot.rotation);
        Animator animator = ai.GetComponent<Animator>();
        animator.speed = 1f;
        animator.SetFloat("Forward", 0f);
        animator.SetFloat("Turn", 0f);
        holder = ai.GetComponent<CocoaHolder>();
        return ai.transform;
    }

    private static IEnumerator Run(float seconds, System.Action<float> step)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            step(Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        step(1f);
    }

    private static IEnumerator Fade(Graphic g, float from, float to, float seconds)
    {
        return Run(seconds, t => SetAlpha(g, Mathf.Lerp(from, to, t)));
    }

    private static void SetAlpha(Graphic g, float a)
    {
        Color c = g.color; c.a = a; g.color = c;
    }

    private Text MakeText(string value, int size, Vector2 pos, Vector2 area)
    {
        Text t = new GameObject("Text", typeof(Text), typeof(Shadow)).GetComponent<Text>();
        t.transform.SetParent(canvas, false);
        t.font = font; t.fontSize = size; t.text = value; t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter; t.supportRichText = true; t.raycastTarget = false;
        t.rectTransform.sizeDelta = area; t.rectTransform.anchoredPosition = pos;
        return t;
    }

    private Image MakeImage(Sprite sprite, Vector2 pos, Vector2 area)
    {
        Image i = new GameObject("Image", typeof(Image)).GetComponent<Image>();
        i.transform.SetParent(canvas, false);
        i.sprite = sprite; i.raycastTarget = false;
        i.rectTransform.sizeDelta = area; i.rectTransform.anchoredPosition = pos;
        return i;
    }
}
