using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(Animator), typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class UnityChan2DController : MonoBehaviour
{
    public float maxSpeed = 10f;
    public float jumpPower = 1000f;
    public Vector2 backwardForce = new Vector2(-4.5f, 5.4f);

    public LayerMask whatIsGround;

    private Animator m_animator;
    private BoxCollider2D m_boxcollier2D;
    private Rigidbody2D m_rigidbody2D;
    private bool m_isGround;
    private const float m_centerY = 1.5f;

    private State m_state = State.Normal;

    void Reset()
    {
        Awake();

        // UnityChan2DController
        maxSpeed = 10f;
        jumpPower = 1000;
        backwardForce = new Vector2(-4.5f, 5.4f);
        whatIsGround = 1 << LayerMask.NameToLayer("Ground");

        // Transform
        transform.localScale = new Vector3(1, 1, 1);

        // Rigidbody2D
        m_rigidbody2D.gravityScale = 3.5f;
        m_rigidbody2D.freezeRotation = true;

        // BoxCollider2D
        m_boxcollier2D.size = new Vector2(1, 2.5f);
        m_boxcollier2D.offset = new Vector2(0, -0.25f);

        // Animator
        m_animator.applyRootMotion = false;
    }

    void Awake()
    {
        m_animator = GetComponent<Animator>();
        m_boxcollier2D = GetComponent<BoxCollider2D>();
        m_rigidbody2D = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (m_state != State.Damaged)
        {
            float x = ReadHorizontal();
            bool jump = ReadJumpDown();
            Move(x, jump);
        }
    }

    // 旧 Input Manager の標準設定 (Horizontal: ←→/AD/ジョイスティックX軸、Jump: Space/ジョイスティックボタン0) と同等。
    // キーボードは旧 Input.GetAxis("Horizontal") (gravity=3, sensitivity=3, dead=0.001, snap=true) を再現する:
    //   押下中は 3 unit/s で目標(±1)へ加速 (0 -> 1 に約0.33秒)、離すと 3 unit/s で 0 へ減速、
    //   逆向きを入れた瞬間は snap で 0 に戻してから加速し直す。
    // ゲームパッドは旧設定どおりスムージングなし (dead=0.19 のアナログ値をそのまま使用)。
    // 元との差(数値): 加速/減速レート・dead・snap は旧設定と同値 (差 0)。キーとスティックの併用時はキー入力が 0 のときだけスティック値を採る点のみ旧実装(軸ごとに最大値を採用)と異なる。
    const float KeyGravity = 3f;
    const float KeySensitivity = 3f;
    const float KeyDead = 0.001f;
    float m_keyAxis;

    float ReadHorizontal()
    {
        float target = 0f;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) target -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) target += 1f;
        }

        // snap: 現在値と逆向きの入力が来たら 0 から始める
        if (target != 0f && m_keyAxis != 0f && Mathf.Sign(target) != Mathf.Sign(m_keyAxis)) m_keyAxis = 0f;
        float rate = (target != 0f ? KeySensitivity : KeyGravity) * Time.deltaTime;
        m_keyAxis = Mathf.MoveTowards(m_keyAxis, target, rate);
        if (Mathf.Abs(m_keyAxis) < KeyDead) m_keyAxis = 0f;

        float x = m_keyAxis;
        var pad = Gamepad.current;
        if (x == 0f && pad != null)
        {
            float s = pad.leftStick.x.ReadValue();
            if (Mathf.Abs(s) > 0.19f) x = s;
        }
        return x;
    }
    static bool ReadJumpDown()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        return (kb != null && kb.spaceKey.wasPressedThisFrame)
            || (pad != null && pad.buttonSouth.wasPressedThisFrame);
    }
    void Move(float move, bool jump)
    {
        if (Mathf.Abs(move) > 0)
        {
            Quaternion rot = transform.rotation;
            transform.rotation = Quaternion.Euler(rot.x, Mathf.Sign(move) == 1 ? 0 : 180, rot.z);
        }

        m_rigidbody2D.linearVelocity = new Vector2(move * maxSpeed, m_rigidbody2D.linearVelocity.y);

        m_animator.SetFloat("Horizontal", move);
        m_animator.SetFloat("Vertical", m_rigidbody2D.linearVelocity.y);
        m_animator.SetBool("isGround", m_isGround);

        if (jump && m_isGround)
        {
            m_animator.SetTrigger("Jump");
            SendMessage("Jump", SendMessageOptions.DontRequireReceiver);
            m_rigidbody2D.AddForce(Vector2.up * jumpPower);
        }
    }

    void FixedUpdate()
    {
        Vector2 pos = transform.position;
        Vector2 groundCheck = new Vector2(pos.x, pos.y - (m_centerY * transform.localScale.y));
        Vector2 groundArea = new Vector2(m_boxcollier2D.size.x * 0.49f, 0.05f);

        m_isGround = Physics2D.OverlapArea(groundCheck + groundArea, groundCheck - groundArea, whatIsGround);
        m_animator.SetBool("isGround", m_isGround);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.tag == "DamageObject" && m_state == State.Normal)
        {
            m_state = State.Damaged;
            StartCoroutine(INTERNAL_OnDamage());
        }
    }

    IEnumerator INTERNAL_OnDamage()
    {
        m_animator.Play(m_isGround ? "Damage" : "AirDamage");
        m_animator.Play("Idle");

        SendMessage("OnDamage", SendMessageOptions.DontRequireReceiver);

        m_rigidbody2D.linearVelocity = new Vector2(transform.right.x * backwardForce.x, transform.up.y * backwardForce.y);

        yield return new WaitForSeconds(.2f);

        while (m_isGround == false)
        {
            yield return new WaitForFixedUpdate();
        }
        m_animator.SetTrigger("Invincible Mode");
        m_state = State.Invincible;
    }

    void OnFinishedInvincibleMode()
    {
        m_state = State.Normal;
    }

    enum State
    {
        Normal,
        Damaged,
        Invincible,
    }
}
