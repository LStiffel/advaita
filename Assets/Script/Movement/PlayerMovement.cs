using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public CharacterController2D controller;
    public Animator animator;
    public float runSpeed = 40f;
    public DialogueManager dialogueManager;

    private float horizontalMove = 0f;
    private bool jump = false;

    private PlayerInput playerInput;
    private InputAction moveAction;
    private InputAction jumpAction;

    // Awake is called before the first frame update
    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        var actionMap = playerInput.actions.FindActionMap("Player");

        moveAction = actionMap["Move"];
        jumpAction = actionMap["Jump"];

        if (dialogueManager == null)
            dialogueManager = FindFirstObjectByType<DialogueManager>();
    }

    private void OnEnable()
    {
        jumpAction.performed += OnJump;
    }

    private void OnDisable()
    {
        jumpAction.performed -= OnJump;
    }

    // Update is called once per frame
    private void Update()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        float inputX = input.x;
        if (input.x != 0 && CanMove())
        {
            inputX = input.x > 0 ? 1f : -1f;
        }
        else
        {
            inputX = 0f;
        }
        horizontalMove = inputX * runSpeed;
        animator.SetFloat("Speed", Mathf.Abs(horizontalMove));
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        if (IsInDialogue()) return;
        jump = true;
    }

    public void OnFall()
    {
        animator.SetBool("IsJumping", true);
    }

    public void OnLanding()
    {
        animator.SetBool("IsJumping", false);
    }

    private bool IsInDialogue()
    {
        return dialogueManager != null && dialogueManager.IsDialogueRunning();
    }

    public bool CanMove()
    {
        if (IsInDialogue())
            return false;

        if ((GetComponent<PlayerBlock>().IsBlocking || GetComponent<PlayerBlock>().isParrying) && controller.IsGrounded())
        {
            return false;
        }
        else
        {
            return true;
        }
    }

    // FixedUpdate is called at a fixed interval and is independent of frame rate. Put physics code here.
    private void FixedUpdate()
    {
        controller.Move(horizontalMove * Time.fixedDeltaTime, jump);
        jump = false;
    }
}
