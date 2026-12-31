# Arm Menu UI Template

This folder is the starting point for a small world-space arm menu.

- `BlankArmMenu.prefab` is a 20 cm by 12.5 cm canvas with a visible white square placeholder and a `Tracked Device Graphic Raycaster` for XR input.
- The setup tool parents a translucent placeholder torso and arms to the XR Origin, so they move with the user. It places the menu above the right forearm, with its vertical panel plane containing the elbow-to-wrist axis.
- `ArmMenuAnchor` follows the forearm and places the panel 14 cm above it. Adjust `alongForearm`, `aboveArmMeters`, or `rotationOffset` in the Inspector.

To create or rebuild the preview, open `SampleScene` and choose **Tools > Arm UI > Build Blank Arm Menu Setup**. The command saves the active scene. In `RayToggleDemo`, hold the right mouse button and drag to rotate the desktop view; left-click still tests the color button. The editor Scene grid is only a preview guide, so removing the runtime ground leaves no ground surface in the Game view.
