using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.UI;

public sealed class QuestLab : MonoBehaviour
{
    [SerializeField] private Shader specimenShader;
    [SerializeField] private Shader rayShader;
    [SerializeField] private GameObject[] models = new GameObject[3];
    [SerializeField] private Material highlight;
    [SerializeField] private RectTransform board;
    [SerializeField] private RectTransform intro;
    [SerializeField] private Button saveScoreButton;
    [SerializeField] private Button enterLabButton;

    private static readonly Color Ink = new Color32(230, 241, 246, 255);
    private static readonly Color Soft = new Color32(175, 204, 216, 255);
    private static readonly Color Mint = new Color32(132, 236, 204, 255);
    private readonly Vector3[] positions = new Vector3[3];
    private readonly Material[] originalMaterials = new Material[3];
    private LabSession session = new LabSession();
    private Font font;
    private RectTransform content;
    private int mode, selected;
    private bool entered, consent, large, information, help, reviewing, modifying, evidence;
    private string status = "";
    private float cursor;
    private bool dirty;

    private void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        for (int i = 0; i < models.Length; i++)
        {
            int specimen = i;
            positions[i] = models[i].transform.localPosition;
            originalMaterials[i] = models[i].GetComponent<Renderer>().sharedMaterial;
            models[i].GetComponent<XRGrabInteractable>().selectEntered.AddListener(_ =>
            {
                if (mode == 0 || reviewing) Select(specimen);
            });
            models[i].SetActive(false);
        }
        saveScoreButton.onClick.AddListener(() =>
        {
            consent = !consent;
            saveScoreButton.GetComponentInChildren<Text>().text = consent ? "Save score: ON" : "Save score: OFF";
        });
        enterLabButton.onClick.AddListener(() =>
        {
            entered = true;
            intro.gameObject.SetActive(false);
            dirty = true;
        });
    }

#if UNITY_EDITOR
    public void CreateSceneObjects(Func<string, Material, Material> saveMaterial, Action<Mesh> saveMesh)
    {
        var ivory = Surface("Ivory", new Color32(232, 214, 171, 255), saveMaterial);
        highlight = Surface("Selected specimen", Mint, saveMaterial);
        var rayMaterial = saveMaterial("Controller ray", new Material(rayShader));
        var eye = CreateRig(rayMaterial);
        CreateRoom(ivory, saveMaterial, saveMesh);
        CreateBoard(eye);

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        intro = Rect("Welcome panel", board, 0, 0, 820, 710);
        content = intro;
        cursor = 25;
        Text("VBONE   /   ANATOMY LAB", 30, 48, Mint);
        Text("AI VR Anatomy Lab", 43, 69, Ink);
        Body("Point and press the trigger to use this panel. Aim at a specimen, squeeze the grip, then turn your wrist to rotate it.", 112);
        Body("The simulated assistant uses predefined rules. Your quiz attempts stay in this session. Saving only the latest score on this device is optional.", 122);
        saveScoreButton = AddButton("Save score: OFF", 28, 764);
        cursor += 57;
        enterLabButton = AddButton("Enter lab", 28, 764);
        content = null;
    }

    private Material Surface(string name, Color color, Func<string, Material, Material> saveMaterial)
    {
        var material = new Material(specimenShader) { color = color };
        material.SetFloat("_Glossiness", .17f);
        return saveMaterial(name, material);
    }

    private Camera CreateRig(Material rayMaterial)
    {
        var manager = new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        var events = new GameObject("XR Event System");
        events.AddComponent<EventSystem>();
        var ui = events.AddComponent<XRUIInputModule>();
        ui.enableMouseInput = true;
        ui.enableTouchInput = false;

        var rigObject = new GameObject("XR Origin");
        rigObject.SetActive(false);
        var origin = rigObject.AddComponent<XROrigin>();
        var offset = new GameObject("Camera Floor Offset");
        offset.transform.SetParent(rigObject.transform, false);
        var head = new GameObject("XR Camera");
        head.tag = "MainCamera";
        head.transform.SetParent(offset.transform, false);
        var eye = head.AddComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color32(13, 25, 36, 255);
        eye.nearClipPlane = .05f;
        eye.farClipPlane = 30;
        head.AddComponent<AudioListener>();
        Pose(head, "<XRHMD>", "centerEye");
        origin.Camera = eye;
        origin.CameraFloorOffsetObject = offset;
        origin.CameraYOffset = 1.40f;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        offset.transform.localPosition = Vector3.up * origin.CameraYOffset;

        Controller(offset.transform, manager, "LeftHand", rayMaterial);
        Controller(offset.transform, manager, "RightHand", rayMaterial);
        rigObject.SetActive(true);
        return eye;
    }

    private static void Pose(GameObject target, string path, string prefix)
    {
        var tracking = target.AddComponent<TrackedPoseDriver>();
        string position = prefix.Length == 0 ? "pointerPosition" : prefix + "Position";
        string rotation = prefix.Length == 0 ? "pointerRotation" : prefix + "Rotation";
        tracking.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value, path + "/" + position));
        tracking.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value, path + "/" + rotation));
        tracking.trackingStateInput = new InputActionProperty(new InputAction("Tracking State", InputActionType.Value, path + "/trackingState"));
    }

    private void Controller(Transform parent, XRInteractionManager manager, string hand, Material rayMaterial)
    {
        var controller = new GameObject(hand + " Ray");
        controller.transform.SetParent(parent, false);
        string path = "<XRController>{" + hand + "}";
        Pose(controller, path, "");
        var ray = controller.AddComponent<XRRayInteractor>();
        ray.interactionManager = manager;
        ray.enableUIInteraction = true;
        ray.maxRaycastDistance = 6;
        BindButton(ray.selectInput, path, "gripPressed", "grip");
        BindButton(ray.uiPressInput, path, "triggerPressed", "trigger");

        var line = controller.AddComponent<LineRenderer>();
        line.sharedMaterial = rayMaterial;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        var visual = controller.AddComponent<XRInteractorLineVisual>();
        visual.lineWidth = .007f;
        visual.validColorGradient = RayGradient(Mint);
        visual.invalidColorGradient = RayGradient(new Color(.55f, .72f, .8f, .42f));
        var visibility = controller.AddComponent<QuestRayTracking>();
        visibility.Configure(path, ray, visual, line);
    }

    private static Gradient RayGradient(Color color)
    {
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
            new[] { new GradientAlphaKey(color.a, 0), new GradientAlphaKey(color.a, 1) });
        return gradient;
    }

    private static void BindButton(XRInputButtonReader reader, string path, string button, string analog)
    {
        reader.inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction;
        reader.inputActionPerformed.AddBinding(path + "/" + button);
        reader.inputActionValue.AddBinding(path + "/" + analog);
    }

    private void CreateRoom(Material ivory, Func<string, Material, Material> saveMaterial, Action<Mesh> saveMesh)
    {
        var floor = Surface("Floor", new Color32(34, 54, 65, 255), saveMaterial);
        var wall = Surface("Wall", new Color32(24, 44, 55, 255), saveMaterial);
        var bench = Surface("Counter", new Color32(48, 81, 87, 255), saveMaterial);
        Block("Floor", new Vector3(0, -.07f, 1.5f), new Vector3(9, .12f, 9), floor);
        Block("Rear wall", new Vector3(0, 2, 3.25f), new Vector3(9, 4, .12f), wall);
        Block("Left wall", new Vector3(-3.7f, 2, 1.1f), new Vector3(.12f, 4, 5), wall);
        Block("Specimen counter", new Vector3(-.66f, .88f, 1.96f), new Vector3(1.30f, .13f, .66f), bench);
        for (int i = 0; i < models.Length; i++)
        {
            models[i] = BoneModel.Create(i, transform, ivory);
            saveMesh(models[i].GetComponent<MeshFilter>().sharedMesh);
            models[i].transform.localPosition = new Vector3(-1.06f + i * .39f, 1.26f, 1.91f);
            models[i].transform.localScale = Vector3.one * .19f;
            var body = models[i].AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            var grab = models[i].AddComponent<XRGrabInteractable>();
            grab.trackPosition = false;
            grab.trackRotation = true;
            grab.trackScale = false;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.matchAttachPosition = false;
        }
    }

    private void Block(string title, Vector3 position, Vector3 size, Material material)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = title;
        block.transform.SetParent(transform, false);
        block.transform.localPosition = position;
        block.transform.localScale = size;
        block.GetComponent<Renderer>().sharedMaterial = material;
        block.GetComponent<Collider>().enabled = false;
    }

    private void CreateBoard(Camera eye)
    {
        var surface = new GameObject("World-space lab console", typeof(RectTransform), typeof(Canvas),
            typeof(TrackedDeviceGraphicRaycaster), typeof(GraphicRaycaster), typeof(Image));
        board = (RectTransform)surface.transform;
        board.SetParent(transform, false);
        board.localPosition = new Vector3(.54f, 1.42f, 1.93f);
        board.localScale = Vector3.one * .00138f;
        board.sizeDelta = new Vector2(820, 710);
        var canvas = surface.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = eye;
        var background = surface.GetComponent<Image>();
        background.color = new Color32(13, 29, 42, 255);
        background.raycastTarget = false;
    }
#endif

    private void LateUpdate()
    {
        if (dirty) Refresh();
    }

    private void Refresh()
    {
        dirty = false;
        if (content)
        {
            content.gameObject.SetActive(false);
            Destroy(content.gameObject);
        }
        content = Rect("Console content", board, 0, 0, 820, 710);
        cursor = 25;
        Text("VBONE   /   ANATOMY LAB", 30, 48, Mint);
        bool showQuiz = entered && mode == 1 && !reviewing && !session.Finished;
        bool showExplore = entered && (mode == 0 || reviewing);
        for (int i = 0; i < models.Length; i++)
        {
            models[i].SetActive(showExplore || (showQuiz && i == session.Target));
            models[i].transform.localPosition = showQuiz ? positions[1] : positions[i];
            models[i].GetComponent<Renderer>().sharedMaterial = showExplore && i == selected ? highlight : originalMaterials[i];
        }

        Row(("Explore", () => Open(0)), ("Practice quiz", () => Open(1)), ("Data & access", () => Open(2)));
        cursor += 12;
        if (mode == 2) Settings();
        else if (showExplore) Explore();
        else Quiz();
    }

    private void Explore()
    {
        Text(reviewing ? "Compare specimens" : "Explore the arm", 38, 60, Ink);
        Body("Aim at a specimen and hold grip to select and rotate it.", 54);
        BoneChoices(Select, true);
        Text(LabSession.Bones[selected], 31, 45, Mint);
        Row((information ? "Close information" : "Open information", () => information = !information),
            ("Reset orientation", () => models[selected].transform.rotation = Quaternion.identity));
        Row((help ? "Close assistant" : "Ask simulated assistant", () => { help = !help; status = ""; }));
        if (help)
        {
            Body("You asked about " + LabSession.Bones[selected] + ". Rotate it to compare its ends. " + LabSession.Details[selected], 102);
            Row(("Flag guidance", () => { session.Reports.Add("Guidance for " + LabSession.Bones[selected]); help = false; status = "Guidance flagged."; }));
        }
        else if (information) Body(LabSession.Clues[selected] + " " + LabSession.Details[selected], 112);
        if (status.Length > 0) Text(status, 24, 42, Mint);
        if (reviewing) Row(("Return to this question", () => { reviewing = false; information = help = false; status = ""; }));
    }

    private void Quiz()
    {
        if (session.Finished)
        {
            Text("Practice results", 38, 57, Ink);
            Body(session.FirstTry + " / 3 correct on the first try.", 46, Mint);
            History();
            Row(("Start a new quiz", () => { session = new LabSession(); Open(1); }));
            return;
        }

        if (evidence)
        {
            Text("Attempt history", 38, 55, Ink);
            History();
            Row(("Return to question", () => evidence = false));
            return;
        }

        Text("Question " + (session.Question + 1) + " of 3", 38, 56, Ink);
        Body("Which bone is shown?", 46);
        if (!session.Correct)
            BoneChoices(choice => { session.Answer(choice); modifying = false; status = ""; }, false);
        if (session.Correct)
        {
            Body("Correct. " + LabSession.Clues[session.Target], 96, Mint);
            Row(("Continue", Next));
        }
        else if (session.Misses > 0)
            Body("That answer does not match. Try again.", 43, Mint);
        else Row(("Reset orientation", () => models[session.Target].transform.rotation = Quaternion.identity));

        if (session.Offer)
        {
            Text("Optional comparison", 31, 46, Ink);
            Body("You chose " + LabSession.Bones[session.LastWrong] + " incorrectly at least twice. You might be mixing up specimens. The assistant is unsure why.", 101);
            Row(("Accept comparison", () => Review(session.Target)),
                ("Modify specimen", () => modifying = !modifying),
                ("Reject and mute", () => { session.Reject(); status = "Suggestions muted for this quiz."; }));
            if (modifying) BoneChoices(Review, false);
            else Row(("View attempts", () => evidence = true),
                ("Flag suggestion", () => { session.Reports.Add("Suggestion for question " + (session.Question + 1)); session.Reject(); status = "Suggestion flagged and muted."; }));
        }
        else if (session.Misses == 1 && !session.Correct && !session.Muted)
            Body("Help stays on request after a single error.", 48);
        if (status.Length > 0) Body(status, 60, Mint);
    }

    private void History()
    {
        int count = session.Attempts.Count;
        int first = Mathf.Max(count - 8, 0);
        if (first > 0) Body("Showing the latest 8 of " + count + " attempts.", 42);
        for (int i = first; i < count; i++) Text(session.Attempts[i], large ? 29 : 24, 38, Soft);
    }

    private void Settings()
    {
        Text("Data & accessibility", 38, 62, Ink);
        Row((large ? "Larger text: ON" : "Larger text: OFF", () => large = !large),
            (consent ? "Save score: ON" : "Save score: OFF", () => consent = !consent));
        Body("Attempts and flags are held in memory. Optional saving stores only your latest first-try score on this device.", 110);
        if (PlayerPrefs.HasKey("Vbone.LatestFirstTry"))
        {
            Body("Saved score: " + PlayerPrefs.GetInt("Vbone.LatestFirstTry") + " / 3", 49, Mint);
            Row(("Delete saved score", () => { PlayerPrefs.DeleteKey("Vbone.LatestFirstTry"); PlayerPrefs.Save(); }));
        }
        else Body("No saved score.", 48, Mint);
        Body("Flags in this quiz: " + session.Reports.Count, 47);
    }

    private void Next()
    {
        models[session.Target].transform.rotation = Quaternion.identity;
        session.Next();
        if (session.Finished && consent)
        {
            PlayerPrefs.SetInt("Vbone.LatestFirstTry", session.FirstTry);
            PlayerPrefs.Save();
        }
    }

    private void Open(int next)
    {
        mode = next;
        reviewing = modifying = evidence = information = help = false;
        status = "";
    }

    private void Select(int index)
    {
        if (selected == index) return;
        selected = index;
        help = false;
        status = "";
        dirty = true;
    }

    private void Review(int index)
    {
        Select(index);
        reviewing = information = true;
        modifying = false;
    }

    private void BoneChoices(Action<int> choose, bool showSelected)
    {
        var choices = new (string, Action)[3];
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            choices[i] = ((showSelected && selected == i ? "• " : "") + LabSession.Bones[i], () => choose(index));
        }
        Row(choices);
    }

    private void Body(string message, float height) => Body(message, height, Soft);
    private void Body(string message, float height, Color color) => Text(message, large ? 31 : 25, height, color);
    private void Text(string message, int size, float height, Color color)
    {
        Label(Rect("Text", content, 28, cursor, 764, height), message, size, color, TextAnchor.UpperLeft);
        cursor += height;
    }

    private void Row(params (string caption, Action action)[] entries)
    {
        float width = (764 - 10 * (entries.Length - 1)) / entries.Length;
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            var button = AddButton(entry.caption, 28 + i * (width + 10), width);
            button.onClick.AddListener(() => { entry.action(); dirty = true; });
        }
        cursor += 57;
    }

    private Button AddButton(string caption, float x, float width)
    {
        var rect = Rect(caption, content, x, cursor, width, 49);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color32(36, 61, 76, 255);
        colors.highlightedColor = new Color32(58, 103, 105, 255);
        colors.pressedColor = new Color32(27, 84, 84, 255);
        colors.selectedColor = colors.normalColor;
        button.colors = colors;
        Label(Rect("Caption", rect, 6, 1, width - 12, 47), caption, large ? 25 : 22, Ink, TextAnchor.MiddleCenter);
        return button;
    }

    private void Label(RectTransform rect, string message, int size, Color color, TextAnchor anchor)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.text = message;
        label.fontSize = size;
        label.color = color;
        label.alignment = anchor;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
    }

    private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }
}

