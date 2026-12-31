using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>Small OpenXR controller-ray button with a mouse fallback for desktop preview.</summary>
public class RayToggleDemo : MonoBehaviour
{
    private static readonly Color Orange = new Color(1f, 0.38f, 0.04f);
    private static readonly Color Blue = new Color(0.08f, 0.38f, 1f);
    float moveSpeed = 5f; // make this adjustable in user settings
    float maxRayDrawDistance = 1000f;
    float mouseLookSensitivity = 0.15f;
    float desktopYaw;
    float desktopPitch;
    private Camera view;
    private static Transform runtimeRoot;

    private Transform button;
    private Renderer buttonRenderer;
    private TextMesh stateLabel;
    private LineRenderer rayLine;
    private Material orangeMat, blueMat, rayMat;
    
    private bool isBlue;
    private bool wasPressed;
    
    private InputAction handPosition;
    private InputAction handRotation;
    private InputAction handTracked;
    private InputAction triggerPressed;
    private InputAction triggerValue;

    void Awake()
    {   
        // Input System bindings work with OpenXR runtimes and Unity's XR Device Simulator.
        handPosition = new InputAction("Right Hand Position", InputActionType.Value,
            "<XRController>{RightHand}/devicePosition", expectedControlType: "Vector3");
        handRotation = new InputAction("Right Hand Rotation", InputActionType.Value,
            "<XRController>{RightHand}/deviceRotation", expectedControlType: "Quaternion");
        handTracked = new InputAction("Right Hand Tracked", InputActionType.Button,
            "<XRController>{RightHand}/isTracked", expectedControlType: "Button");
        triggerPressed = new InputAction("Right Hand Trigger Pressed", InputActionType.Button,
            "<XRController>{RightHand}/triggerPressed");
        triggerValue = new InputAction("Right Hand Trigger Value", InputActionType.Value,
            "<XRController>{RightHand}/trigger", expectedControlType: "Axis");
    }

    void OnEnable()
    {
        handPosition?.Enable();
        handRotation?.Enable();
        handTracked?.Enable();
        triggerPressed?.Enable();
        triggerValue?.Enable();
    }

    void OnDisable()
    {
        handPosition?.Disable();
        handRotation?.Disable();
        handTracked?.Disable();
        triggerPressed?.Disable();
        triggerValue?.Disable();
    }

    void OnDestroy()
    {
        handPosition?.Dispose();
        handRotation?.Dispose();
        handTracked?.Dispose();
        triggerPressed?.Dispose();
        triggerValue?.Dispose();
    }

    void Start()
    {
        // initial settings
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 20; // remove in production code; just for me so my computer doesn't heat up

        view = GetComponent<Camera>();
        if (view == null) view = Camera.main;
        if (view == null) return;

        // Keep every generated object under one root so restarts remove the whole demo.
        GameObject oldRoot = runtimeRoot != null ? runtimeRoot.gameObject : GameObject.Find("Ray Toggle Demo Runtime");
        Destroy(oldRoot);
        runtimeRoot = new GameObject("Ray Toggle Demo Runtime").transform;

        // Give the desktop Game view a predictable camera pose. The XR runtime supplies the pose in a headset build.
        if (Application.isEditor && !XRSettings.isDeviceActive)
        {
            view.transform.localPosition = Vector3.zero;
            view.transform.localRotation = Quaternion.identity;
            desktopYaw = 0f;
            desktopPitch = 0f;

            // Use a mouse-controlled camera only when no XR headset is active.
            Behaviour poseDriver = view.GetComponent("TrackedPoseDriver") as Behaviour;
            if (poseDriver != null) poseDriver.enabled = false;
        }

        // The Scene view's editor grid provides the desktop preview reference surface.
        orangeMat = MakeMaterial(Orange, "Button Orange");
        blueMat = MakeMaterial(Blue, "Button Blue");
        rayMat = MakeMaterial(Color.white, "Pointer Ray");

        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Color Toggle Button";

        button = board.transform;
        button.SetParent(runtimeRoot, true);
        button.position = new Vector3(0f, 1f, 1f);
        button.rotation = view.transform.rotation;
        button.localScale = new Vector3(1.05f, 0.78f, 0.12f); 
        buttonRenderer = board.GetComponent<Renderer>();
        buttonRenderer.material = orangeMat;

        var title = MakeText("(PICO SPACE PROGRAM)", 0.032f, Color.white, 0.20f); PositionText(title, new Vector3(0f, 1f, 1f));
        var hint = MakeText("Point + trigger / mouse click", 0.049f, Color.white, -0.49f); PositionText(hint, new Vector3(0f, -1f, 1f));
        stateLabel = MakeText("ORANGE", 0.025f, Color.white, 0f); stateLabel.name = "Button State Label"; PositionText(stateLabel, new Vector3(0.5f, 0f, 1f));
        // stateLabel.transform.Rotate(0f, 90f, 0f);

        var lineObject = new GameObject("Ray Pointer");
        lineObject.transform.SetParent(runtimeRoot, true);
        rayLine = lineObject.AddComponent<LineRenderer>(); // I think this should be able to change as the user faces a different direction
        rayLine.positionCount = 2;
        rayLine.startWidth = 0.008f;
        rayLine.endWidth = 0.004f;
        rayLine.material = rayMat;
        rayLine.enabled = false;

        KeepOneAudioListener();
    }

    void LateUpdate() => KeepOneAudioListener();

    void KeepOneAudioListener()
    {
        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include); // is this correct? I had to change it since it showed a deprecation non-legacy warning
        AudioListener keep = view != null ? view.GetComponent<AudioListener>() : null;
        if (keep == null)
        {
            foreach (AudioListener listener in listeners)
            {
                if (listener.enabled) { keep = listener; break; }
            }
        }
        foreach (AudioListener listener in listeners)
        {
            if (listener == keep) listener.enabled = true;
            else if (listener.enabled) listener.enabled = false;
        }
    }

    void Update()
    {
        if (button == null) return;
        bool pressed = false;
        bool hasRay = false;
        Ray pointer = default;
        bool xrHandAvailable = handPosition.controls.Count > 0 &&
            handRotation.controls.Count > 0 && handTracked.controls.Count > 0 &&
            handTracked.IsPressed();
        if (xrHandAvailable)
        {
            Vector3 pos = handPosition.ReadValue<Vector3>();
            Quaternion rot = handRotation.ReadValue<Quaternion>();
            Transform trackingOrigin = view.transform.root;
            pointer = new Ray(trackingOrigin.TransformPoint(pos), trackingOrigin.TransformDirection(rot * Vector3.forward));
            hasRay = true;
            bool down = triggerPressed.IsPressed() || triggerValue.ReadValue<float>() > 0.75f;
            pressed = down && !wasPressed;
            wasPressed = down;
        }
        else // the else case handles if no XR hand is available -- e.g. laptop testing
        {
            wasPressed = false;
            if (Application.isEditor)
            {
                Mouse mouse = Mouse.current;
                if (mouse != null && Keyboard.current != null)
                {
                    pointer = view.ScreenPointToRay(mouse.position.ReadValue());
                    hasRay = true;
                    pressed = mouse.leftButton.wasPressedThisFrame;

                    // Hold the right mouse button and drag to rotate the desktop view.
                    if (mouse.rightButton.isPressed)
                    {
                        Vector2 drag = mouse.delta.ReadValue();
                        desktopYaw += drag.x * mouseLookSensitivity;
                        desktopPitch = Mathf.Clamp(desktopPitch - drag.y * mouseLookSensitivity, -80f, 80f);
                        view.transform.localRotation = Quaternion.Euler(desktopPitch, desktopYaw, 0f);
                    }

                    if (Keyboard.current.spaceKey.isPressed) transform.Translate(Vector3.up * moveSpeed * Time.deltaTime);
                    if (Keyboard.current.qKey.isPressed) transform.Translate(Vector3.up * -1*moveSpeed * Time.deltaTime);
                    if (Keyboard.current.wKey.isPressed) transform.Translate(Vector3.forward * moveSpeed * Time.deltaTime);
                    if (Keyboard.current.sKey.isPressed) transform.Translate(Vector3.forward * -1*moveSpeed * Time.deltaTime);
                    if (Keyboard.current.dKey.isPressed) transform.Translate(Vector3.right * moveSpeed * Time.deltaTime);
                    if (Keyboard.current.aKey.isPressed) transform.Translate(Vector3.right * -1*moveSpeed * Time.deltaTime);
                }
            }
        }
        rayLine.enabled = hasRay;
        if (!hasRay) return;
        Vector3 end = pointer.origin + pointer.direction * maxRayDrawDistance;
        if (Physics.Raycast(pointer, out RaycastHit hit, float.PositiveInfinity))
        {
            end = hit.point;
            if (pressed && hit.transform == button)
            {
                isBlue = !isBlue;
                buttonRenderer.material = isBlue ? blueMat : orangeMat;
                if (stateLabel != null) stateLabel.text = isBlue ? "BLUE" : "ORANGE";
            }
        }
        rayLine.SetPosition(0, pointer.origin);
        rayLine.SetPosition(1, end);
    }

    TextMesh MakeText(string value, float size, Color color, float depth)
    {
        var go = new GameObject(value);
        go.transform.SetParent(runtimeRoot, true);
        var text = go.AddComponent<TextMesh>();
        text.text = value;
        text.fontSize = 96;
        text.characterSize = size;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
        go.transform.localPosition = new Vector3(0f, 0f, depth);
        return text;
    }

    void PositionText(TextMesh text, Vector3 delta)
    {
        text.transform.position = button.position + delta;
        text.transform.rotation = Quaternion.LookRotation(text.transform.position - view.transform.position, view.transform.up);
        text.transform.localScale = Vector3.one;
    }

    static Material MakeMaterial(Color color, string label)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = label, color = color };
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * 0.18f);
        return material;
    }
}


/*
former problems loading the project (RayToggleDemo.cs), log outputs below:

SpaceProgramButtonTest/Assets/Scripts/RayToggleDemo.cs: Exception thrown: System.ComponentModel.Win32Exception (2): An error occurred trying to start process 'dotnet' with working directory '/Users/ibrahimnadeem/Documents/ChatGPT/Pico Space XR Hackathon/SpaceProgramButtonTest'. No such file or directory
   at System.Diagnostics.Process.ForkAndExecProcess(ProcessStartInfo startInfo, String resolvedFilename, String[] argv, String[] envp, String cwd, Boolean setCredentials, UInt32 userId, UInt32 groupId, UInt32[] groups, Int32& stdinFd, Int32& stdoutFd, Int32& stderrFd, Boolean usesTerminal, Boolean throwOnNoExec)
   at System.Diagnostics.Process.StartCore(ProcessStartInfo startInfo)
   at System.Diagnostics.Process.Start(ProcessStartInfo startInfo)
   at Microsoft.CodeAnalysis.MSBuild.BuildHostProcessManager.<GetBuildHostAsync>g__NoLock_GetBuildHostAsync|18_0(BuildHostProcessKind buildHostKind, String projectOrSolutionFilePath, String dotnetPath, CancellationToken cancellationToken)
   at Microsoft.CodeAnalysis.MSBuild.BuildHostProcessManager.GetBuildHostAsync(BuildHostProcessKind buildHostKind, String projectOrSolutionFilePath, String dotnetPath, CancellationToken cancellationToken)
   at Microsoft.CodeAnalysis.LanguageServer.FileBasedPrograms.CanonicalMiscellaneousFilesProjectProvider.LoadCanonicalProjectAsync(CancellationToken cancellationToken)
   at Microsoft.CodeAnalysis.LanguageServer.FileBasedPrograms.CanonicalMiscellaneousFilesProjectProvider.LoadCanonicalProjectAsync(CancellationToken cancellationToken)
   at Microsoft.CodeAnalysis.LanguageServer.FileBasedPrograms.CanonicalMiscellaneousFilesProjectProvider.GetProjectInfoAsync(String miscDocumentPath, CancellationToken cancellationToken)
   at Microsoft.CodeAnalysis.LanguageServer.FileBasedPrograms.FileBasedProgramsProjectSystem.TryLoadProjectInMSBuildHostAsync(BuildHostProcessManager buildHostProcessManager, String documentPath, CancellationToken cancellationToken)
   at Microsoft.CodeAnalysis.LanguageServer.HostWorkspace.LanguageServerProjectLoader.ReloadProjectAsync(String projectPath, ToastErrorReporter toastErrorReporter, BuildHostProcessManager buildHostProcessManager, CancellationToken cancellationToken)
2026-12-30 19:59:24.065 [info] [textDocument/_vs_getProjectContexts] [FileBasedProgramsProjectSystem] Completed (re)load of 1 project(s) in 00:00:00.0283126
*/
