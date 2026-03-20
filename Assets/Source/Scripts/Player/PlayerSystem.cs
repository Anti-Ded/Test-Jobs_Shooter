using TestJobsTDS.Core;
using TestJobsTDS.Enemies;
using Unity.Mathematics;
using UnityEngine;

namespace TestJobsTDS.Player
{
    public class PlayerSystem : GameSystem
    {
        [Header("References")]
        [SerializeField] Transform playerRoot;

        [Header("Camera")]
        [SerializeField] Transform cameraRoot;
        [SerializeField] float cameraSmooth = 8f;

        Vector3 _velocity;

        public override void OnUpdate()
        {
            if (playerRoot == null) return;
            HandleMovement();
        }

        public override void OnLateUpdate()
        {
            if (cameraRoot == null) return;
            FollowCamera();
        }

        void HandleMovement()
        {
            Vector3 input = game.joystick;

#if UNITY_EDITOR
            // В редакторе — WASD
            UnityEngine.InputSystem.Keyboard kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                if (h != 0f || v != 0f)
                    input = new Vector3(h, 0f, v).normalized;
            }
#endif

            if (input.sqrMagnitude < 0.01f) return;

            Vector3 move = input * config.playerSpeed * Time.deltaTime;
            playerRoot.position += move;

            playerRoot.rotation = Quaternion.LookRotation(
                new Vector3(input.x, 0f, input.z));
        }

        void FollowCamera()
        {
            cameraRoot.position = Vector3.SmoothDamp(
                cameraRoot.position, playerRoot.position, ref _velocity, 1f / cameraSmooth);
        }
    }
}