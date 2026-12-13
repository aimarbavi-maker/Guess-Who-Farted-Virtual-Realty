Source: https://github.com/Another-Axiom/GorillaLocomotion (MIT License, see LICENSE)
Player.cs and Surface.cs are the original files from that repository.
Changes: Rigidbody.velocity was renamed to Rigidbody.linearVelocity (Unity 6), the rig scale and long-arms
fields were added, and verticalLaunchScale lets the upward part of a push count less (1 = original).
Tuned values used in the PlayerRig come from the repository's own "Gorilla Rig" example prefab.
