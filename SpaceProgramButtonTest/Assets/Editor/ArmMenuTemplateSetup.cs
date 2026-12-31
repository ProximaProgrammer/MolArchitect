using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>Builds a first-person placeholder body and reusable world-space arm UI canvas.</summary>
public static class ArmMenuTemplateSetup
{
    const string UiFolder = "Assets/UI/ArmMenuTemplate";
    const string PrefabPath = UiFolder + "/BlankArmMenu.prefab";
    const string MaterialPath = UiFolder + "/ArmPlaceholder.mat";
    const string SetupName = "Arm UI Placeholder Setup";

    [MenuItem("Tools/Arm UI/Build Blank Arm Menu Setup")]
    public static void Build()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            EditorUtility.DisplayDialog("Arm UI setup", "The active scene needs a Main Camera first.", "OK");
            return;
        }

        EnsureFolder("Assets/UI");
        EnsureFolder(UiFolder);
        Material placeholderMaterial = GetPlaceholderMaterial();
        GameObject canvasPrefab = GetOrCreateCanvasPrefab();

        GameObject oldSetup = GameObject.Find(SetupName);
        if (oldSetup != null)
            Undo.DestroyObjectImmediate(oldSetup);

        // Remove the earlier standalone canvas created from the generic UI instructions.
        GameObject standaloneMenu = GameObject.Find("MenuList");
        if (standaloneMenu != null)
            Undo.DestroyObjectImmediate(standaloneMenu);

        GameObject setup = new GameObject(SetupName);
        Undo.RegisterCreatedObjectUndo(setup, "Create arm UI placeholder setup");
        setup.transform.SetParent(mainCamera.transform.root, false);
        setup.transform.localPosition = Vector3.zero;
        setup.transform.localRotation = Quaternion.identity;
        ArmBodyFollowCamera bodyFollow = setup.AddComponent<ArmBodyFollowCamera>();
        bodyFollow.viewer = mainCamera;

        Transform body = NewGroup("Dummy User Body", setup.transform);
        CreatePrimitive("Torso", PrimitiveType.Capsule, body, new Vector3(0f, 0.86f, 0f),
            Quaternion.identity, new Vector3(0.30f, 0.50f, 0.18f), placeholderMaterial);

        // The rig is worn at the XR Origin; the forearms extend forward from shoulder height.
        Vector3 leftShoulder = new Vector3(-0.22f, 1.31f, 0.02f);
        Vector3 leftElbow = new Vector3(-0.35f, 1.18f, 0.18f);
        Vector3 leftWrist = new Vector3(-0.47f, 1.12f, 0.42f);
        Vector3 rightShoulder = new Vector3(0.22f, 1.31f, 0.02f);
        Vector3 rightElbow = new Vector3(0.35f, 1.18f, 0.18f);
        Vector3 rightWrist = new Vector3(0.48f, 1.12f, 0.42f);

        CreateSegment("Left Upper Arm", body, leftShoulder, leftElbow, 0.055f, placeholderMaterial);
        CreateSegment("Left Forearm", body, leftElbow, leftWrist, 0.045f, placeholderMaterial);
        CreatePrimitive("Left Hand", PrimitiveType.Sphere, body, leftWrist,
            Quaternion.identity, Vector3.one * 0.09f, placeholderMaterial);
        CreateSegment("Right Upper Arm", body, rightShoulder, rightElbow, 0.055f, placeholderMaterial);
        CreateSegment("Right Forearm", body, rightElbow, rightWrist, 0.045f, placeholderMaterial);
        CreatePrimitive("Right Hand", PrimitiveType.Sphere, body, rightWrist,
            Quaternion.identity, Vector3.one * 0.09f, placeholderMaterial);

        Transform elbowAnchor = NewGroup("Right Elbow Anchor", body);
        elbowAnchor.localPosition = rightElbow;
        Transform wristAnchor = NewGroup("Right Wrist Anchor", body);
        wristAnchor.localPosition = rightWrist;

        GameObject menu = (GameObject)PrefabUtility.InstantiatePrefab(canvasPrefab, setup.scene);
        Undo.RegisterCreatedObjectUndo(menu, "Create blank arm menu canvas");
        menu.name = "MenuList (Blank Arm UI Template)";
        menu.transform.SetParent(setup.transform, true);

        Canvas canvas = menu.GetComponent<Canvas>();
        canvas.worldCamera = mainCamera;
        ArmMenuAnchor anchor = menu.GetComponent<ArmMenuAnchor>();
        anchor.elbow = elbowAnchor;
        anchor.wrist = wristAnchor;
        anchor.facingCamera = mainCamera;

        ConfigureEventSystem();
        Selection.activeGameObject = menu;
        EditorSceneManager.MarkSceneDirty(setup.scene);
        bool saved = EditorSceneManager.SaveScene(setup.scene);
        AssetDatabase.SaveAssets();
        Debug.Log(saved
            ? "Arm UI placeholder and blank Canvas prefab created; active scene saved."
            : "Arm UI placeholder created, but the active scene did not save.");
    }

    static GameObject GetOrCreateCanvasPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        bool alreadyExists = prefab != null;
        GameObject template = alreadyExists
            ? PrefabUtility.LoadPrefabContents(PrefabPath)
            : new GameObject("MenuList", typeof(RectTransform), typeof(Canvas));
        if (template.GetComponent<CanvasScaler>() == null) template.AddComponent<CanvasScaler>();
        GraphicRaycaster graphicRaycaster = template.GetComponent<GraphicRaycaster>();
        if (graphicRaycaster != null) Object.DestroyImmediate(graphicRaycaster);
        if (template.GetComponent<TrackedDeviceGraphicRaycaster>() == null) template.AddComponent<TrackedDeviceGraphicRaycaster>();
        if (template.GetComponent<ArmMenuAnchor>() == null) template.AddComponent<ArmMenuAnchor>();

        Canvas canvas = template.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rect = template.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(400f, 250f);
        rect.localScale = Vector3.one * 0.0005f; // 20 cm x 12.5 cm blank panel

        CanvasScaler scaler = template.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.dynamicPixelsPerUnit = 10f;

        Transform whitePanelTransform = template.transform.Find("White Panel Placeholder");
        GameObject whitePanel = whitePanelTransform != null
            ? whitePanelTransform.gameObject
            : new GameObject("White Panel Placeholder", typeof(RectTransform), typeof(Image));
        if (whitePanelTransform == null)
            whitePanel.transform.SetParent(template.transform, false);
        if (whitePanel.GetComponent<Image>() == null)
            whitePanel.AddComponent<Image>();
        whitePanel.transform.SetAsFirstSibling();
        RectTransform panelRect = whitePanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(160f, 160f);
        Image image = whitePanel.GetComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = false;

        EnsureFolder(UiFolder);
        prefab = PrefabUtility.SaveAsPrefabAsset(template, PrefabPath);
        if (alreadyExists)
            PrefabUtility.UnloadPrefabContents(template);
        else
            Object.DestroyImmediate(template);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    static void ConfigureEventSystem()
    {
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(eventSystemObject, "Create XR UI Event System");
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        XRUIInputModule xrModule = eventSystem.GetComponent<XRUIInputModule>();
        if (xrModule == null)
            xrModule = Undo.AddComponent<XRUIInputModule>(eventSystem.gameObject);
        xrModule.enableBuiltinActionsAsFallback = true;

        foreach (BaseInputModule module in eventSystem.GetComponents<BaseInputModule>())
        {
            if (module != xrModule && module.enabled)
                Undo.RecordObject(module, "Disable competing UI input module");
            if (module != xrModule)
                module.enabled = false;
        }
    }

    static Transform NewGroup(string name, Transform parent)
    {
        GameObject group = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(group, "Create " + name);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    static void CreateSegment(string name, Transform parent, Vector3 start, Vector3 end,
        float radius, Material material)
    {
        Vector3 delta = end - start;
        CreatePrimitive(name, PrimitiveType.Capsule, parent, (start + end) * 0.5f,
            Quaternion.FromToRotation(Vector3.up, delta.normalized),
            new Vector3(radius * 2f, delta.magnitude * 0.5f, radius * 2f), material);
    }

    static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent,
        Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material)
    {
        GameObject instance = GameObject.CreatePrimitive(type);
        Undo.RegisterCreatedObjectUndo(instance, "Create " + name);
        instance.name = name;
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = localPosition;
        instance.transform.localRotation = localRotation;
        instance.transform.localScale = localScale;
        instance.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = instance.GetComponent<Collider>();
        if (collider != null)
            Undo.DestroyObjectImmediate(collider);
        return instance;
    }

    static Material GetPlaceholderMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader) { name = "Arm Placeholder Blue Gray" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        ConfigureTransparentMaterial(material);
        return material;
    }

    static void ConfigureTransparentMaterial(Material material)
    {
        Color tint = new Color(0.28f, 0.43f, 0.55f, 0.32f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
        material.color = tint;
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string folderName = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
