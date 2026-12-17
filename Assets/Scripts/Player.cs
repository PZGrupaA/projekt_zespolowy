using UnityEngine;

namespace Zaliczenie
{
    public class Player : MonoBehaviour
    {
        public const float Speed = 175f;
        public const float JumpVelocity = 400f;
        const float Gravity = 980f;

        public Stats stats = new Stats { maxHealth = 1000, defence = 10, attack = 3 };
        public Rigidbody2D Body { get; private set; }
        public float Horizontal { get; private set; }
        public bool JumpPressed { get; private set; }
        public int Facing { get; private set; } = 1;
        public bool IsGrounded { get; private set; }
        public bool CanShoot => canShoot;

        Health health;
        SpriteRenderer sprite;
        StateMachine movement;
        Vector3 spawnPoint;
        bool jumpRequested;
        bool canShoot = true;
        float shootTimer;
        public float ShootCooldown { get; private set; } = 1f;

        Sprite[] idleFrames;
        Sprite[] attackFrames;
        float animTime;
        float attackAnimTimer;
        float spriteScale = 1f;

        void Awake()
        {
            tag = "Player";
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
                gameObject.layer = playerLayer;

            GameData.ApplySavedStatsToRuntime();
            stats.maxHealth = GameData.MaxHealth;
            stats.attack = GameData.Attack;

            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 2;

            idleFrames = Resources.LoadAll<Sprite>("Sprites/Character-idle");
            attackFrames = Resources.LoadAll<Sprite>("Sprites/Character-attack");

            if (idleFrames != null && idleFrames.Length > 0)
                sprite.sprite = idleFrames[0];
            else
                sprite.sprite = SpriteBank.LoadSingle("Character");

            if (sprite.sprite != null && sprite.sprite.pixelsPerUnit > 1f)
            {
                spriteScale = sprite.sprite.pixelsPerUnit;
                transform.localScale = Vector3.one * spriteScale;
            }

            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box == null)
                box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(16f / spriteScale, 24f / spriteScale);
            box.offset = new Vector2(0f, 12f / spriteScale);

            Body = GetComponent<Rigidbody2D>();
            if (Body == null)
                Body = gameObject.AddComponent<Rigidbody2D>();
            Body.gravityScale = 0f;
            Body.freezeRotation = true;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;

            health = GetComponent<Health>();
            if (health == null)
                health = gameObject.AddComponent<Health>();

            Transform existingHp = transform.Find("HP");
            HealthBar bar;
            if (existingHp != null)
            {
                bar = existingHp.GetComponent<HealthBar>();
                if (bar == null)
                    bar = existingHp.gameObject.AddComponent<HealthBar>();
                existingHp.localScale = Vector3.one / spriteScale;
                existingHp.localPosition = new Vector3(0f, 34f / spriteScale, 0f);
            }
            else
            {
                bar = new GameObject("HP").AddComponent<HealthBar>();
                bar.transform.SetParent(transform, false);
                bar.transform.localScale = Vector3.one / spriteScale;
                bar.transform.localPosition = new Vector3(0f, 34f / spriteScale, 0f);
            }

            health.Init(stats.maxHealth);
            bar.Bind(health);

            Transform existingWeapon = transform.Find("fireball");
            if (existingWeapon == null)
            {
                GameObject weapon = new GameObject("fireball");
                weapon.transform.SetParent(transform, false);
                weapon.transform.localScale = Vector3.one / spriteScale;
                weapon.transform.localPosition = new Vector3(0f, 14f / spriteScale, 0f);
                weapon.AddComponent<FireballVisual>();
            }
            else if (existingWeapon.GetComponent<FireballVisual>() == null)
            {
                existingWeapon.gameObject.AddComponent<FireballVisual>();
            }

            movement = new StateMachine();
            movement.Register("idle_state", new IdleState(), this);
            movement.Register("walk_state", new WalkState(), this);
            movement.Register("jump_state", new JumpState(), this);
            movement.Change("idle_state");
        }

        void Start()
        {
            spawnPoint = transform.position;
        }

        void Update()
        {
            if (Time.timeScale == 0f)
                return;

            Horizontal = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                Horizontal -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                Horizontal += 1f;

            if (Input.GetKeyDown(KeyCode.Space))
                jumpRequested = true;

            if (!canShoot)
            {
                shootTimer -= Time.deltaTime;
                if (shootTimer <= 0f)
                    canShoot = true;
            }

            bool clickShoot = Input.GetMouseButtonDown(0) && !IsMouseOverHudCorner();
            bool keyShoot = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if ((clickShoot || keyShoot) && canShoot)
                Shoot();

            UpdateAnimation();

            if (transform.position.y < -400f && health != null && health.Current > 0)
                health.DamageTaken(health.Current, true);
        }

        void UpdateAnimation()
        {
            if (attackAnimTimer > 0f && attackFrames != null && attackFrames.Length > 0)
            {
                attackAnimTimer -= Time.deltaTime;
                float progress = 1f - Mathf.Clamp01(attackAnimTimer / 0.45f);
                int frame = Mathf.Clamp(Mathf.FloorToInt(progress * attackFrames.Length), 0, attackFrames.Length - 1);
                sprite.sprite = attackFrames[frame];
                return;
            }

            if (idleFrames != null && idleFrames.Length > 0)
            {
                float fps = Mathf.Abs(Horizontal) > 0.01f ? 14f : 8f;
                animTime += Time.deltaTime;
                sprite.sprite = idleFrames[(int)(animTime * fps) % idleFrames.Length];
            }
        }

        void FixedUpdate()
        {
            JumpPressed = jumpRequested;
            IsGrounded = CheckGround();
            movement.PhysicsUpdate(Time.fixedDeltaTime);

            Vector2 velocity = Body.linearVelocity;
            if (!IsGrounded)
                velocity.y -= Gravity * Time.fixedDeltaTime;
            else if (velocity.y < 0f)
                velocity.y = 0f;
            Body.linearVelocity = velocity;

            jumpRequested = false;
            JumpPressed = false;
        }

        public void ConsumeJump()
        {
            jumpRequested = false;
            JumpPressed = false;
        }

        public void SetHorizontalSpeed(float speedX)
        {
            Vector2 velocity = Body.linearVelocity;
            velocity.x = speedX;
            Body.linearVelocity = velocity;
        }

        public void SetVerticalSpeed(float speedY)
        {
            Vector2 velocity = Body.linearVelocity;
            velocity.y = speedY;
            Body.linearVelocity = velocity;
        }

        public void Face(float direction)
        {
            if (direction < 0f)
            {
                Facing = -1;
                sprite.flipX = true;
            }
            else if (direction > 0f)
            {
                Facing = 1;
                sprite.flipX = false;
            }
        }

        void Shoot()
        {
            GameObject bulletObject = new GameObject("fireball");
            bulletObject.transform.position = transform.position + Vector3.up * 14f + Vector3.right * (Facing * 12f);
            Projectile bullet = bulletObject.AddComponent<Projectile>();
            bullet.direction = Facing;
            bullet.shooter = "Player";
            bullet.damage = 50 * stats.attack;
            bullet.cooldown = 1f;

            canShoot = false;
            ShootCooldown = bullet.cooldown;
            shootTimer = ShootCooldown;
            attackAnimTimer = 0.45f;
        }

        bool CheckGround()
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 2f;
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 5f, MapMask());
                return false;

            float gap = transform.position.y - hit.point.y;
            if (gap > 3.5f)
                return false;

            if (gap > 0.02f && Body.linearVelocity.y <= 0.5f)
            {
                Vector3 pos = transform.position;
                pos.y = hit.point.y;
                transform.position = pos;
            }

            return true;
        }

        public static int MapMask()
        {
            int map = LayerMask.NameToLayer("Map");
            if (map < 0)
                return Physics2D.DefaultRaycastLayers;
            return 1 << map;
        }

        static bool IsMouseOverHudCorner()
        {
            Vector3 mouse = Input.mousePosition;
            float guiY = Screen.height - mouse.y;
            return mouse.x > Screen.width - 170f && guiY < 48f;
        }

        public void OnDied()
        {
            attackAnimTimer = 0f;
            movement.Change("idle_state");

            CheckpointManager checkpoints = CheckpointManager.Instance;
            if (checkpoints != null && checkpoints.HasCheckpoint)
            {
                checkpoints.RespawnPlayerAtCheckpoint(this);
                return;
            }

            GameData.ResetLevelCollectibles();
            if (LetterBag.Instance != null)
                LetterBag.Instance.ResetBag();

            if (ArenaBootstrap.Instance != null)
            {
                ArenaBootstrap.Instance.RestartArena();
                return;
            }

            UnityEngine.SceneManagement.SceneManager.LoadScene("Arena");
        }
    }
}
