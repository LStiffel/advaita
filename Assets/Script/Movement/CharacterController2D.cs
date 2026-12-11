using UnityEngine;
using UnityEngine.Events;
using System.Collections;

public class CharacterController2D : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float m_JumpForce = 400f;
    [Range(0, .3f)][SerializeField] private float m_MovementSmoothing = .05f;
    [SerializeField] private bool m_AirControl = false;
    [SerializeField] private float m_DashForce = 25f;
    [SerializeField] private float limitFallSpeed = 25f;
    [SerializeField] private float m_WallStickDuration = 0.5f; // Temps immobile sur le mur avant de commencer à glisser

    [Header("Ground & Wall Detection")]
    [SerializeField] private LayerMask m_WhatIsGround;
    [SerializeField] private Transform m_GroundCheck;
    [SerializeField] private Transform m_WallCheck;

    [Header("Events")]
    public UnityEvent OnFallEvent;
    public UnityEvent OnLandEvent;

    private Rigidbody2D m_Rigidbody2D;
    private Collider2D m_Collider;
    private Animator animator;

    private bool m_Grounded;
    private bool m_FacingRight = true;
    private bool m_IsWall = false;
    private bool isWallSliding = false;
    private bool isDashing = false;
    private bool canMove = true;
    private bool isFrozen = false;
    private bool canDoubleJump = true;
    private bool canCheck = false;
    private bool limitVelOnWallJump = false;
    private bool wallJumpChain = false; // Vrai après un wall jump, jusqu'au prochain mur ou à l'atterrissage
    private float wallDir = 0f; // Côté du mur détecté : 1 = droite, -1 = gauche
    private Coroutine endSlideRoutine;
    private float wallStickEndTime = 0f; // Jusqu'à ce moment, le perso reste immobile sur le mur
    private float lastAirVelocityY = 0f; // Vitesse verticale au pas physique précédent, en l'air : force de l'atterrissage (GameFeel)

    private Vector3 velocity = Vector3.zero;
    private float jumpWallStartX = 0;
    private float jumpWallDistX = 0;

    const float k_GroundedRadius = .2f;
    const float k_WallSkin = .05f;        // Distance max entre le corps et le mur pour s'y accrocher
    const float k_WallProbeHeight = .4f;
    const float k_WallStickSpeed = 2f;    // Légère poussée vers le mur pour garder le contact en glissant
    const float k_DashDuration = 0.16f;   // 80 % de l'ancien dash (0.2 s) à vitesse égale
    const float k_RunSpeed = 10f;         // Vitesse max de course (move * 10f dans Move())
    private readonly RaycastHit2D[] dashHits = new RaycastHit2D[8];

    private void Awake()
    {
        m_Rigidbody2D = GetComponent<Rigidbody2D>();
        foreach (Collider2D col in GetComponents<Collider2D>())
        {
            if (!col.isTrigger)
            {
                m_Collider = col;
                break;
            }
        }
        animator = GetComponent<Animator>();

        // Toujours en continu : en sortie de dash le perso garde de la vitesse pendant quelques pas physiques,
        // et en détection discrète il traverse les bords (sans épaisseur) du collider de la tilemap.
        m_Rigidbody2D.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (OnFallEvent == null)
            OnFallEvent = new UnityEvent();

        if (OnLandEvent == null)
            OnLandEvent = new UnityEvent();
    }

    private void FixedUpdate()
    {
        bool wasGrounded = m_Grounded;
        m_Grounded = false;

        Collider2D[] groundColliders = Physics2D.OverlapCircleAll(m_GroundCheck.position, k_GroundedRadius, m_WhatIsGround);
        foreach (Collider2D collider in groundColliders)
        {
            if (collider.gameObject != gameObject)
            {
                m_Grounded = true;

                if (!wasGrounded)
                {
                    OnLandEvent.Invoke();
                    // Vitesse d'avant le contact (le sol l'a déjà annulée) ; ignore le faux atterrissage juste après un saut
                    GameFeel.Land(this, -lastAirVelocityY);
                    lastAirVelocityY = 0f; // plusieurs colliders de sol sous les pieds : un seul atterrissage
                    wallJumpChain = false;
                    if (!m_IsWall && !isDashing)
                        canDoubleJump = true;

                    if (m_Rigidbody2D.linearVelocity.y < 0f)
                        EndWallJumpLimit();
                }
            }
        }

        m_IsWall = false;

        if (!m_Grounded)
        {
            OnFallEvent.Invoke();

            // Le mur doit toucher le corps (à k_WallSkin près), pas seulement être à portée du wall check.
            // Le wall check ne sert qu'à choisir le côté et la hauteur de la détection.
            float side = Mathf.Sign(m_WallCheck.position.x - transform.position.x);
            Bounds bounds = m_Collider.bounds;
            Vector2 probeCenter = new Vector2(bounds.center.x + side * (bounds.extents.x + k_WallSkin * 0.5f), m_WallCheck.position.y);
            Collider2D[] wallColliders = Physics2D.OverlapBoxAll(probeCenter, new Vector2(k_WallSkin, k_WallProbeHeight), 0f, m_WhatIsGround);
            foreach (Collider2D collider in wallColliders)
            {
                if (collider.gameObject != gameObject && !collider.isTrigger)
                {
                    m_IsWall = true;
                    wallDir = side;
                }
            }
        }

        lastAirVelocityY = m_Grounded ? 0f : m_Rigidbody2D.linearVelocity.y;

        HandleWallJumpVelocityLimit();
    }

    private void HandleWallJumpVelocityLimit()
    {
        if (limitVelOnWallJump)
        {
            if (m_Rigidbody2D.linearVelocity.y < -0.5f)
                EndWallJumpLimit();

            jumpWallDistX = (jumpWallStartX - transform.position.x) * transform.localScale.x;
            // Distance de poussée du wall jump : 4 unités + une demi-largeur du perso
            float maxDist = 4f + 0.5f * m_Collider.bounds.size.x;

            if (jumpWallDistX < -0.5f && jumpWallDistX > -1f)
                canMove = true;
            else if (jumpWallDistX < -1f && jumpWallDistX >= -maxDist)
            {
                canMove = true;
                m_Rigidbody2D.linearVelocity = new Vector2(10f * transform.localScale.x, m_Rigidbody2D.linearVelocity.y);
            }
            else if (jumpWallDistX < -maxDist || jumpWallDistX > 0)
            {
                EndWallJumpLimit();
                m_Rigidbody2D.linearVelocity = new Vector2(0, m_Rigidbody2D.linearVelocity.y);
            }
        }
    }

    // Fin de la poussée du wall jump : rend toujours le contrôle (canMove est coupé pendant la poussée).
    // Sinon, si la poussée s'arrête avant 0.5 unité (ex : se cogner la tête juste après le saut), le joueur reste bloqué.
    private void EndWallJumpLimit()
    {
        limitVelOnWallJump = false;
        canMove = true;
    }

    public void Move(float move, bool jump)
    {
        if (isFrozen)
        {
            m_Rigidbody2D.linearVelocity = Vector2.zero;
            return;
        }

        if (!canMove)
        {
            move = 0f;
            jump = false;
        }

        if (isDashing)
        {
            m_Rigidbody2D.linearVelocity = new Vector2(GetDashVelocityX(), 0);
            return;
        }

        if (m_Grounded || m_AirControl)
        {
            if (m_Rigidbody2D.linearVelocity.y < -limitFallSpeed)
                m_Rigidbody2D.linearVelocity = new Vector2(m_Rigidbody2D.linearVelocity.x, -limitFallSpeed);

            Vector3 targetVelocity = new Vector2(move * 10f, m_Rigidbody2D.linearVelocity.y);
            m_Rigidbody2D.linearVelocity = Vector3.SmoothDamp(m_Rigidbody2D.linearVelocity, targetVelocity, ref velocity, m_MovementSmoothing);

            if (move > 0 && !m_FacingRight && !isWallSliding && !isDashing)
                Flip();
            else if (move < 0 && m_FacingRight && !isWallSliding && !isDashing)
                Flip();
        }

        // Mur d'abord : si le perso accroche un mur ce tick-ci, le saut devient un wall jump et rien d'autre.
        // Sinon le double saut puis le wall jump s'enchaînent dans le même pas physique et leurs AddForce s'additionnent.
        bool wallJumped = HandleWallSlide(move, jump);
        HandleJump(jump && !wallJumped);
    }

    private void HandleJump(bool jump)
    {
        if (m_Grounded && jump)
        {
            animator?.SetBool("IsJumping", true);
            animator?.SetBool("JumpUp", true);
            m_Grounded = false;
            m_Rigidbody2D.AddForce(new Vector2(0f, m_JumpForce));
            canDoubleJump = true;
            GameFeel.Jump(this);
        }
        else if (!m_Grounded && jump && canDoubleJump && !isWallSliding)
        {
            canDoubleJump = false;
            m_Rigidbody2D.linearVelocity = new Vector2(m_Rigidbody2D.linearVelocity.x, 0);
            m_Rigidbody2D.AddForce(new Vector2(0f, m_JumpForce / 1.2f));
            animator?.SetBool("IsDoubleJumping", true);
            GameFeel.DoubleJump(this);
        }
    }

    // Renvoie vrai si un wall jump a été effectué
    private bool HandleWallSlide(float move, bool jump)
    {
        // Le joueur pousse pour s'éloigner du mur
        bool pushingAway = move * wallDir < -0.1f;

        if (m_IsWall && !m_Grounded)
        {
            // Après un wall jump, on accroche le mur suivant immédiatement, même en montant.
            // Sinon (saut normal à côté d'un mur), on attend de tomber.
            if (!isWallSliding && !pushingAway && (m_Rigidbody2D.linearVelocity.y < 0 || wallJumpChain))
            {
                if (wallJumpChain)
                {
                    wallJumpChain = false;
                    EndWallJumpLimit();
                }
                StartWallSlide();
            }

            if (!isWallSliding)
                return false;

            if (jump)
            {
                animator?.SetBool("IsJumping", true);
                animator?.SetBool("JumpUp", true);
                m_Rigidbody2D.linearVelocity = Vector2.zero;
                m_Rigidbody2D.AddForce(new Vector2(-wallDir * m_JumpForce * 1.2f, m_JumpForce));
                GameFeel.WallJump(this, wallDir);
                jumpWallStartX = transform.position.x;
                limitVelOnWallJump = true;
                wallJumpChain = true;
                canDoubleJump = true;
                CancelWallSlide();
                canMove = false;
                return true;
            }

            // Pousser pour partir lance un court délai avant de lâcher le mur (évite de décrocher par erreur)
            if (pushingAway)
            {
                if (endSlideRoutine == null)
                    endSlideRoutine = StartCoroutine(WaitToEndSliding());
            }
            else
            {
                StopEndSlideRoutine();
            }

            // Tant qu'on glisse (délai compris), on reste collé au mur.
            // À l'arrivée, on reste immobile m_WallStickDuration secondes (ni montée ni descente), puis on glisse à -5
            float vy = Time.time < wallStickEndTime ? 0f : -5f;
            m_Rigidbody2D.linearVelocity = new Vector2(wallDir * k_WallStickSpeed, vy);
            // Remet à zéro le SmoothDamp de Move(), sinon il garde un élan vers le mur quand on le lâche
            velocity = Vector3.zero;
        }
        else if (isWallSliding && (m_Grounded || canCheck))
        {
            CancelWallSlide();
            canDoubleJump = true;

            // Mur perdu en l'air sans pousser pour partir (ex : dépassé le haut en glissant vers le haut) :
            // on se retourne vers le mur pour que le wall check le retrouve si on retombe.
            // Au sol, on ne touche pas à l'orientation : Move() s'en occupe selon l'input.
            if (!m_Grounded && !pushingAway && (m_FacingRight ? 1f : -1f) != wallDir)
                Flip();
        }

        return false;
    }

    private void StartWallSlide()
    {
        isWallSliding = true;
        StopEndSlideRoutine();
        wallStickEndTime = Time.time + m_WallStickDuration;

        // Dos au mur, quelle que soit l'orientation actuelle (Move() a pu retourner le perso ce tick-ci)
        bool facingWall = (m_FacingRight ? 1f : -1f) == wallDir;
        if (facingWall)
            Flip();
        // Wall check derrière le perso (donc côté mur)
        m_WallCheck.localPosition = new Vector3(-Mathf.Abs(m_WallCheck.localPosition.x), m_WallCheck.localPosition.y, 0);

        StartCoroutine(WaitToCheck(0.1f));
        animator?.SetBool("IsWallSliding", true);
        canDoubleJump = true;
    }

    private void CancelWallSlide()
    {
        isWallSliding = false;
        StopEndSlideRoutine();
        m_WallCheck.localPosition = new Vector3(Mathf.Abs(m_WallCheck.localPosition.x), m_WallCheck.localPosition.y, 0);
        animator?.SetBool("IsWallSliding", false);
    }

    public void Dash()
    {
        CancelWallSlide(); // Important pour éviter les bugs visuels
        StartCoroutine(DashCooldown());
        GameFeel.Dash(this, Mathf.Sign(transform.localScale.x), k_DashDuration, m_Grounded);
    }

    public void SetCanMove(bool value)
    {
        canMove = value;
    }

    private void Flip()
    {
        m_FacingRight = !m_FacingRight;
        Vector3 theScale = transform.localScale;
        theScale.x *= -1;
        transform.localScale = theScale;
    }

    // Vitesse du dash, réduite si un mur est sur la trajectoire pendant ce pas physique :
    // à cette vitesse, la détection discrète peut faire traverser les murs fins.
    private float GetDashVelocityX()
    {
        float speed = transform.localScale.x * m_DashForce;
        float step = Mathf.Abs(speed) * Time.fixedDeltaTime;
        Vector2 dir = new Vector2(Mathf.Sign(speed), 0f);

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        filter.useTriggers = false;

        int count = m_Collider.Cast(dir, filter, dashHits, step + k_WallSkin);
        float allowed = step;
        for (int i = 0; i < count; i++)
        {
            if (dashHits[i].collider.attachedRigidbody == m_Rigidbody2D)
                continue;
            allowed = Mathf.Min(allowed, Mathf.Max(0f, dashHits[i].distance - k_WallSkin));
        }

        return dir.x * allowed / Time.fixedDeltaTime;
    }

    IEnumerator DashCooldown()
    {
        animator?.SetBool("IsDashing", true);
        isDashing = true;
        m_Rigidbody2D.gravityScale = 0f;
        yield return new WaitForSeconds(k_DashDuration);
        isDashing = false;
        animator?.SetBool("IsDashing", false);
        m_Rigidbody2D.gravityScale = 5f;
        // Ramène la vitesse du dash à la vitesse de course : sans le clamp de GetDashVelocityX(),
        // l'élan restant ne doit pas projeter le perso dans un mur juste après le dash.
        float vx = Mathf.Clamp(m_Rigidbody2D.linearVelocity.x, -k_RunSpeed, k_RunSpeed);
        m_Rigidbody2D.linearVelocity = new Vector2(vx, m_Rigidbody2D.linearVelocity.y);
        velocity = Vector3.zero;
        yield return new WaitForSeconds(0.5f); // Cooldown (optional)
    }

    IEnumerator WaitToCheck(float time)
    {
        canCheck = false;
        yield return new WaitForSeconds(time);
        canCheck = true;
    }

    IEnumerator WaitToEndSliding()
    {
        yield return new WaitForSeconds(0.1f);
        endSlideRoutine = null;
        canDoubleJump = true;
        CancelWallSlide();
        // Plus de poussée vers le mur : Move() emmène le perso dans la direction de l'input
        m_Rigidbody2D.linearVelocity = new Vector2(0f, m_Rigidbody2D.linearVelocity.y);
    }

    private void StopEndSlideRoutine()
    {
        if (endSlideRoutine != null)
        {
            StopCoroutine(endSlideRoutine);
            endSlideRoutine = null;
        }
    }
    
    public bool IsGrounded() => m_Grounded;
}
