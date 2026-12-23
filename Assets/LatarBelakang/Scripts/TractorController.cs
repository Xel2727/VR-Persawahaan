using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Menggerakkan traktor tangan 2 roda dengan CharacterController.
    /// Animasi Idle/Drive/Tilling dijalankan lewat Animator.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public class TractorController : MonoBehaviour
    {
        [Header("Referensi")]
        public PlayerInputReader input;
        public Animator animator;
        public string idleState = "Idle";
        public string driveState = "Drive";
        public string tillingState = "Tilling";

        [Header("Gerak")]
        public float maxSpeed = 6.5f;
        public float reverseSpeed = 2.8f;
        public float acceleration = 5f;
        public float turnSpeed = 55f;
        public float gravity = -24f;

        [Header("Lompat")]
        [Tooltip("Tinggi lompatan dalam meter. 3 m cukup untuk melewati pematang.")]
        public float jumpHeight = 3f;
        public float jumpCooldown = 0.4f;

        [Header("Keamanan Teras")]
        [Tooltip("Beda tinggi maksimum yang masih boleh dilalui saat maju.")]
        public float maxStepDown = 2.5f;
        [Tooltip("Jarak probe ke depan untuk mendeteksi tepi teras (meter).")]
        public float ledgeProbeDistance = 2.2f;
        [Tooltip("Tinggi awal raycast probe tepi.")]
        public float ledgeProbeHeight = 1.8f;
        [Tooltip("Jarak jatuh dari posisi aman yang memicu pemulihan.")]
        public float recoveryDrop = 2.5f;
        [Tooltip("Batas waktu traktor dianggap macet saat gas ditekan (detik).")]
        public float stuckTime = 1f;
        [Tooltip("Perpindahan minimum agar tidak dianggap macet (meter).")]
        public float stuckMoveThreshold = 0.12f;
        public LayerMask groundMask;

        public bool IsRidden { get; private set; }
        public float CurrentSpeed { get { return _speed; } }
        public int JumpCount { get; private set; }

        CharacterController _cc;
        float _speed;
        float _verticalVelocity;
        float _tillingTimer;
        float _jumpCooldown;
        float _jumpBuffer;
        float _coyoteTimer;
        string _currentState;

        Vector3 _lastSafePosition;
        float _lastSafeY;
        float _safeTimer;
        Vector3 _stuckCheckPosition;
        float _stuckTimer;
        float _unstickReverseTimer;
        float _recoverCooldown;
        int _stuckAttempts;
        float _airborneTimer;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_cc != null)
            {
                // Pematang rendah tidak boleh menyangkut.
                _cc.stepOffset = Mathf.Max(_cc.stepOffset, 0.8f);
                _cc.slopeLimit = Mathf.Max(_cc.slopeLimit, 60f);
            }

            if (groundMask.value == 0)
            {
                int groundLayer = LayerMask.NameToLayer("Ground");
                groundMask = groundLayer >= 0 ? 1 << groundLayer : ~0;
            }

            _lastSafePosition = transform.position;
            _lastSafeY = transform.position.y;
            _stuckCheckPosition = transform.position;

            if (input == null) input = FindObjectOfType<PlayerInputReader>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
        }

        void Start()
        {
            PlayState(idleState);
        }

        public void SetRidden(bool ridden)
        {
            IsRidden = ridden;
            _speed = 0f;
            if (!ridden) _tillingTimer = 0f;
            if (animator != null) animator.speed = 1f;
            PlayState(idleState);

            if (!ridden)
            {
                _lastSafePosition = transform.position;
                _lastSafeY = transform.position.y;
            }

            _stuckCheckPosition = transform.position;
            _stuckTimer = 0f;
            _stuckAttempts = 0;
            _unstickReverseTimer = 0f;
            _airborneTimer = 0f;
        }

        public void PlayTilling(float duration)
        {
            _tillingTimer = Mathf.Max(_tillingTimer, duration);
            PlayState(tillingState);
        }

        void Update()
        {
            // Batasi langkah fisika agar lompatan tidak melonjak saat frame drop.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_cc.isGrounded)
                _verticalVelocity = -2f;
            else
                _verticalVelocity += gravity * dt;

            if (_cc.isGrounded) _coyoteTimer = 0.15f;
            else _coyoteTimer -= dt;

            if (_jumpCooldown > 0f) _jumpCooldown -= dt;

            if (!IsRidden)
            {
                _speed = Mathf.MoveTowards(_speed, 0f, acceleration * dt);
                if (animator != null) animator.speed = 1f;
                PlayState(idleState);
                MoveTractor(dt);
                UpdateSafety(dt, 0f);
                return;
            }

            bool blocked = input != null && input.inputBlocked;
            Vector2 move = input != null && !blocked ? input.Move : Vector2.zero;
            float inputThrottle = move.y;
            float throttle = inputThrottle;
            float steer = move.x;

            // Beri dorongan mundur singkat saat tersangkut ringan.
            if (_unstickReverseTimer > 0f)
            {
                _unstickReverseTimer -= dt;
                throttle = -0.7f;
            }

            // Lompat hanya saat traktor di tanah (dengan sedikit buffer).
            if (input != null && !blocked && input.JumpPressed)
                _jumpBuffer = 0.15f;

            if (_jumpBuffer > 0f)
            {
                _jumpBuffer -= dt;
                if (_coyoteTimer > 0f && _jumpCooldown <= 0f)
                {
                    _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                    _jumpCooldown = jumpCooldown;
                    _jumpBuffer = 0f;
                    JumpCount++;
                }
            }

            float targetSpeed = throttle >= 0f
                ? throttle * maxSpeed
                : throttle * reverseSpeed;

            _speed = Mathf.MoveTowards(_speed, targetSpeed, acceleration * dt);

            if (Mathf.Abs(steer) > 0.02f)
                transform.Rotate(0f, steer * turnSpeed * dt, 0f, Space.World);

            // Tahan traktor sebelum tepi teras.
            if (_cc.isGrounded && _speed > 0.1f &&
                _unstickReverseTimer <= 0f && LedgeAhead())
            {
                _speed = Mathf.MoveTowards(_speed, 0f, acceleration * dt * 6f);
            }

            MoveTractor(dt);
            UpdateSafety(dt, inputThrottle);

            if (_tillingTimer > 0f)
            {
                _tillingTimer -= dt;
                if (animator != null) animator.speed = 1f;
                PlayState(tillingState);
            }
            else if (Mathf.Abs(_speed) > 0.15f)
            {
                PlayState(driveState);
                if (animator != null)
                {
                    float t = Mathf.Clamp01(Mathf.Abs(_speed) / Mathf.Max(0.1f, maxSpeed));
                    animator.speed = Mathf.Lerp(0.55f, 1.7f, t);
                }
            }
            else
            {
                if (animator != null) animator.speed = 1f;
                PlayState(idleState);
            }
        }

        void UpdateSafety(float dt, float inputThrottle)
        {
            if (_cc == null) return;

            if (_recoverCooldown > 0f) _recoverCooldown -= dt;

            // Jatuh dari teras: deteksi saat melayang atau setelah mendarat jauh.
            if (_cc.isGrounded)
            {
                if (_recoverCooldown <= 0f && _airborneTimer > 0.5f &&
                    transform.position.y < _lastSafeY - recoveryDrop)
                {
                    Recover("jatuh dari teras");
                    return;
                }

                _airborneTimer = 0f;
            }
            else
            {
                _airborneTimer += dt;
                if (_recoverCooldown <= 0f && _airborneTimer > 0.35f &&
                    transform.position.y < _lastSafeY - recoveryDrop)
                {
                    Recover("jatuh dari teras");
                    return;
                }
            }

            _safeTimer -= dt;
            if (_cc.isGrounded && _safeTimer <= 0f &&
                Mathf.Abs(_speed) > 0.2f && !LedgeAhead() &&
                Vector3.Distance(transform.position, _lastSafePosition) > 1.5f)
            {
                _safeTimer = 0.25f;
                _lastSafePosition = transform.position;
                _lastSafeY = transform.position.y;
            }

            if (!IsRidden || !_cc.isGrounded || inputThrottle <= 0.2f ||
                _unstickReverseTimer > 0f || LedgeAhead())
            {
                _stuckTimer = 0f;
                _stuckCheckPosition = transform.position;
                return;
            }

            _stuckTimer += dt;
            if (_stuckTimer < stuckTime) return;

            float dx = transform.position.x - _stuckCheckPosition.x;
            float dz = transform.position.z - _stuckCheckPosition.z;
            float moved = Mathf.Sqrt(dx * dx + dz * dz);

            _stuckTimer = 0f;
            _stuckCheckPosition = transform.position;

            if (moved >= stuckMoveThreshold)
            {
                _stuckAttempts = 0;
                return;
            }

            _stuckAttempts++;
            if (_stuckAttempts <= 1)
            {
                _unstickReverseTimer = 0.45f;
                _speed = -Mathf.Abs(reverseSpeed) * 0.7f;
                return;
            }

            Recover("tersangkut");
        }

        bool LedgeAhead()
        {
            if (_cc == null || !_cc.isGrounded) return false;

            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) return false;
            forward.Normalize();

            Vector3 origin = transform.position
                + forward * ledgeProbeDistance
                + Vector3.up * ledgeProbeHeight;

            RaycastHit hit;
            if (!Physics.Raycast(origin, Vector3.down, out hit,
                    ledgeProbeHeight + 8f, groundMask, QueryTriggerInteraction.Ignore))
                return true;

            float currentY = GroundY(transform.position);
            return hit.point.y < currentY - maxStepDown;
        }

        float GroundY(Vector3 position)
        {
            RaycastHit hit;
            if (Physics.Raycast(
                    new Vector3(position.x, position.y + 30f, position.z),
                    Vector3.down, out hit, 80f, groundMask, QueryTriggerInteraction.Ignore))
                return hit.point.y;

            return position.y;
        }

        void Recover(string reason)
        {
            if (_cc == null) return;

            Vector3 target = _lastSafePosition + Vector3.up * 0.4f;

            _cc.enabled = false;
            transform.position = target;
            _speed = 0f;
            _verticalVelocity = 0f;
            _unstickReverseTimer = 0f;
            _stuckTimer = 0f;
            _stuckAttempts = 0;
            _stuckCheckPosition = target;
            _lastSafePosition = target;
            _lastSafeY = target.y;
            _recoverCooldown = 1.5f;
            _airborneTimer = 0f;
            _cc.enabled = true;
            Physics.SyncTransforms();

            Debug.Log("[Tractor] Dipulihkan: " + reason);
        }

        void MoveTractor(float dt)
        {
            Vector3 motion = transform.forward * _speed;
            motion.y = _verticalVelocity;
            _cc.Move(motion * dt);
        }

        void PlayState(string stateName)
        {
            if (animator == null || string.IsNullOrEmpty(stateName)) return;
            if (_currentState == stateName) return;
            if (!animator.HasState(0, Animator.StringToHash(stateName))) return;

            animator.Play(stateName, 0, 0f);
            _currentState = stateName;
        }
    }
}
