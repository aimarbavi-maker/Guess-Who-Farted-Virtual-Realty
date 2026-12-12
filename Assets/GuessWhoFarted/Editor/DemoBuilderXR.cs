using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace GuessWhoFarted.EditorTools
{
    // Hands and buttons with Unity's XR Interaction Toolkit (the official, tested interaction scripts):
    // a poke interactor on each index fingertip presses buttons, a direct interactor on each hand grabs.
    public static partial class DemoBuilder
    {
        const int UiLayer = 5;

        /// <summary>A button on a scaled box: trigger box on the UI layer + XRSimpleInteractable + HandButton.</summary>
        static HandButton PokeButton(GameObject go)
        {
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            go.layer = UiLayer;
            // XRI skips trigger colliders when it collects them itself, so list this one explicitly.
            var interactable = go.AddComponent<XRSimpleInteractable>();
            interactable.colliders.Add(box);
            return go.AddComponent<HandButton>();
        }

        /// <summary>Makes an object with a collider and rigidbody grabbable with the grip.</summary>
        static Grabbable MakeGrabbable(GameObject go, bool teacherOnly)
        {
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = true;
            grab.useDynamicAttach = true; // held where the hand touched it, not snapped to its centre
            grab.retainTransformParent = false;
            var g = go.AddComponent<Grabbable>();
            g.teacherOnly = teacherOnly;
            return g;
        }

        /// <summary>The teacher's ruler: hangs on the right of the belt, grab it with the grip, let go and it goes back.</summary>
        static void RulerOnBelt(GameObject ruler, GameObject teacherBody)
        {
            var torso = FindDeep(teacherBody.transform, "Torso");
            var body = teacherBody.transform;
            var holster = new GameObject("Ruler Holster").transform;
            holster.SetParent(torso, true);
            holster.position = torso.position + body.right * 0.26f + body.up * 0.12f + body.forward * 0.04f;
            // Hanging down, a little forward, the grip at the top.
            holster.rotation = Quaternion.LookRotation(Vector3.down + body.forward * 0.25f, body.forward);
            ruler.transform.SetPositionAndRotation(holster.position, holster.rotation);

            SetLayerRecursive(ruler, GrabLayer);
            var rb = ruler.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var box = ruler.AddComponent<BoxCollider>();
            box.isTrigger = true; // no pushing the player around
            box.center = new Vector3(0f, 0f, 0.2f);
            box.size = new Vector3(0.08f, 0.06f, 0.45f);
            var grab = ruler.AddComponent<XRGrabInteractable>();
            grab.colliders.Add(box); // XRI leaves out trigger colliders unless listed
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = false;
            grab.retainTransformParent = true;
            var grip = new GameObject("Grip").transform; // held by the end, pointing forward from the hand
            grip.SetParent(ruler.transform, false);
            grip.localPosition = new Vector3(0f, 0f, 0.04f);
            grab.attachTransform = grip;
            ruler.AddComponent<Holster>().holster = holster;
        }

        /// <summary>The hand camera (see <see cref="HandCamera"/>): a small dark box with a lens in front and a screen on the back.</summary>
        static void BuildHandCamera(Transform rig, Transform head)
        {
            var root = new GameObject("Hand Camera");
            root.transform.SetParent(rig, false); // part of the player prefab; it leaves the rig when the game starts
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            GameObject Part(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(visual.transform, false);
                go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                return go;
            }
            Part(PrimitiveType.Cube, "Body", Vector3.zero, new Vector3(0.16f, 0.1f, 0.05f), Quaternion.identity, Mat("CameraBody", new Color(0.12f, 0.12f, 0.14f)));
            Part(PrimitiveType.Cylinder, "Lens", new Vector3(0f, 0f, 0.035f), new Vector3(0.05f, 0.015f, 0.05f), Quaternion.Euler(90f, 0f, 0f), Mat("CameraLens", new Color(0.05f, 0.05f, 0.06f), smoothness: 0.9f));
            Part(PrimitiveType.Cube, "Record Light", new Vector3(0.06f, 0.038f, 0.026f), new Vector3(0.012f, 0.012f, 0.004f), Quaternion.identity, Mat("CameraLight", new Color(1f, 0.15f, 0.1f), emissive: true));
            var screenMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            string screenPath = $"{Gen}/M_CameraScreen.mat";
            AssetDatabase.DeleteAsset(screenPath);
            AssetDatabase.CreateAsset(screenMat, screenPath);
            // The screen faces backwards (towards whoever holds it); turned around, so flip it back.
            screenMat.SetTextureScale("_BaseMap", new Vector2(-1f, 1f));
            screenMat.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
            var screen = Part(PrimitiveType.Quad, "Screen", new Vector3(0f, 0f, -0.0255f), new Vector3(0.144f, 0.086f, 1f), Quaternion.identity, screenMat);

            var lensGo = new GameObject("Lens Camera");
            lensGo.transform.SetParent(root.transform, false);
            lensGo.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            var cam = lensGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.depth = -20f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.cullingMask = ~0; // includes your own head, like the mirror

            root.layer = GrabLayer;
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.18f, 0.12f, 0.08f);
            var grab = root.AddComponent<XRGrabInteractable>();
            grab.colliders.Add(box);
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.retainTransformParent = false;
            var hc = root.AddComponent<HandCamera>();
            hc.lens = cam;
            hc.screen = screen.GetComponent<Renderer>();
            hc.visual = visual;
            hc.head = head;
            SetLayerRecursive(visual, 0);
            NotStatic(root);
        }

        /// <summary>Grip-to-grab interactor on a hand follower.</summary>
        static void HandGrabInteractor(Transform follower, bool isLeft)
        {
            var go = new GameObject(isLeft ? "Left Grab Interactor" : "Right Grab Interactor");
            go.transform.SetParent(follower, false);
            go.transform.localPosition = new Vector3(0f, -0.02f, 0.05f);
            go.layer = PlayerLayer;
            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.09f;
            var direct = go.AddComponent<XRDirectInteractor>();
            direct.handedness = isLeft ? InteractorHandedness.Left : InteractorHandedness.Right;
            direct.improveAccuracyWithSphereCollider = true; // overlap test, no rigidbody needed
            direct.physicsLayerMask = 1 << GrabLayer;
            direct.physicsTriggerInteraction = QueryTriggerInteraction.Collide;
            string hand = isLeft ? "LeftHand" : "RightHand";
            var reader = new XRInputButtonReader("Select", "Select Value", false, XRInputButtonReader.InputSourceMode.InputAction);
            reader.inputActionPerformed = new InputAction("Select", InputActionType.Button, $"<XRController>{{{hand}}}/{{GripButton}}");
            reader.inputActionValue = new InputAction("Select Value", InputActionType.Value, $"<XRController>{{{hand}}}/{{Grip}}");
            direct.selectInput = reader;
            // Trigger while holding = "activate" (crumples a sheet of paper into a ball).
            var activate = new XRInputButtonReader("Activate", "Activate Value", false, XRInputButtonReader.InputSourceMode.InputAction);
            activate.inputActionPerformed = new InputAction("Activate", InputActionType.Button, $"<XRController>{{{hand}}}/{{TriggerButton}}");
            activate.inputActionValue = new InputAction("Activate Value", InputActionType.Value, $"<XRController>{{{hand}}}/{{Trigger}}");
            direct.activateInput = activate;
        }

        /// <summary>Poke interactor at the tip of a gorilla index finger (presses HandButtons).</summary>
        static void FingertipPoke(Transform indexTip, Transform indexMid, bool isLeft)
        {
            var go = new GameObject(isLeft ? "Left Finger Poke" : "Right Finger Poke");
            go.transform.SetParent(indexTip, false);
            // The last bone has no child: put the tip one bone-length past its start.
            go.transform.position = indexTip.position + (indexTip.position - indexMid.position) * 0.9f;
            var poke = go.AddComponent<XRPokeInteractor>();
            poke.handedness = isLeft ? InteractorHandedness.Left : InteractorHandedness.Right;
            poke.requirePokeFilter = false;  // any touch of a button counts
            poke.physicsLayerMask = 1 << UiLayer;
            poke.physicsTriggerInteraction = QueryTriggerInteraction.Collide;
            poke.pokeHoverRadius = 0.02f;
            poke.pokeSelectWidth = 0.02f;
            poke.enableUIInteraction = false;

            // Touch ball: presses a HandButton as soon as it goes in (and again each time it goes back in).
            go.layer = UiLayer;
            var ball = go.AddComponent<SphereCollider>();
            ball.isTrigger = true;
            ball.radius = 0.012f / Mathf.Max(go.transform.lossyScale.x, 0.0001f);
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            go.AddComponent<FingerTip>().isLeft = isLeft;
        }
    }
}
