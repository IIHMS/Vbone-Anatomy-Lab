using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

public sealed class QuestRayTracking : MonoBehaviour
{
    [SerializeField] private InputAction tracked;
    [SerializeField] private XRRayInteractor ray;
    [SerializeField] private XRInteractorLineVisual visual;
    [SerializeField] private LineRenderer line;

    public void Configure(string path, XRRayInteractor interactor, XRInteractorLineVisual lineVisual, LineRenderer renderer)
    {
        tracked = new InputAction("Controller tracked", InputActionType.Button, path + "/isTracked");
        ray = interactor;
        visual = lineVisual;
        line = renderer;
    }

    private void OnEnable() => tracked?.Enable();
    private void OnDisable() => tracked?.Disable();
    private void OnDestroy() => tracked?.Dispose();

    private void Update()
    {
        bool present = tracked.IsPressed();
        if (ray.enabled == present) return;
        ray.enabled = present;
        visual.enabled = present;
        line.enabled = present;
    }
}
