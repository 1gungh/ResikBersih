using UnityEngine;
using UnityEngine.InputSystem;

namespace RPGM.Gameplay
{
    public class CharacterController2D : MonoBehaviour
    {
        public float speed = 5f;
        public Animator animator;

        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;
        private Vector2 moveInput;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void OnMove(InputValue value)
        {
            moveInput = value.Get<Vector2>();
        }

        void FixedUpdate()
        {
            rb.linearVelocity = moveInput.normalized * speed;

            if (animator != null)
            {
                animator.SetFloat("MoveX", moveInput.x);
                animator.SetFloat("MoveY", moveInput.y);
            }

            if (moveInput.x != 0)
            {
                spriteRenderer.flipX = moveInput.x < 0;
            }
        }
    }
}