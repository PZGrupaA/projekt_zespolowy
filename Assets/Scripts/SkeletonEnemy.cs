using System.Collections;
using UnityEngine;

namespace Zaliczenie
{
    public class SkeletonEnemy : MonoBehaviour
    {
        public const float Speed = 70f;
        const float Gravity = 980f;

        public SpawnPoint Home;
        public Stats stats = new Stats { maxHealth = 150, defence = 10, attack = 10 };

        Rigidbody2D body;
        SpriteRenderer sprite;
        Sprite[] walkFrames;
        Sprite[] attackFrames;
        float frameTime;
        float attackTimer;
        float nextHitTime;
        float nextShotTime;
        int direction = 1;
        bool throwing;
        bool attacking;
        bool isDead;

        void Awake()
        {
            throwing = gameObject.name.IndexOf("throw", System.StringComparison.OrdinalIgnoreCase) >= 0;
            tag = "Enemy";
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
                gameObject.layer = enemyLayer;

            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 4;
            sprite.color = Color.white;

            walkFrames = LoadStrip(throwing ? "Skeleton_throwing_walk" : "Skeleton_walk");
            attackFrames = LoadStrip(throwing ? "Skeleton_throwing_attack" : "Skeleton_attack");
            if (walkFrames.Length == 0)
                walkFrames = LoadStrip(throwing ? "Skeleton_walk" : "Skeleton_throwing_walk");
            if (walkFrames.Length == 0)
                walkFrames = SpriteBank.SliceHorizontal("Przeciwnik_003", 16, 16);
            if (attackFrames.Length == 0)
                attackFrames = walkFrames;

            if (walkFrames.Length > 0 && walkFrames[0] != null)
                sprite.sprite = walkFrames[0];

            float spriteScale = 1f;
            if (sprite.sprite == null)
            {
                sprite.sprite = SpriteBank.Solid(Color.white);
                sprite.color = new Color(0.85f, 0.85f, 0.9f, 1f);
                transform.localScale = new Vector3(16f, 24f, 1f);
                spriteScale = 1f;
            }
            else if (sprite.sprite.pixelsPerUnit > 1f)
            {
                spriteScale = sprite.sprite.pixelsPerUnit;
                transform.localScale = Vector3.one * spriteScale;
            }

            CapsuleCollider2D capsule = GetComponent<CapsuleCollider2D>();
            if (capsule == null)
                capsule = gameObject.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.isTrigger = false;
            if (sprite.sprite != null)
            {
                Bounds b = sprite.sprite.bounds;
                capsule.size = new Vector2(b.size.x * 0.55f, b.size.y * 0.85f);
                capsule.offset = b.center;
            }
            else
            {
                capsule.size = new Vector2(12f / spriteScale, 18f / spriteScale);
            }

            CircleCollider2D hit = GetComponent<CircleCollider2D>();
            if (hit == null)
                hit = gameObject.AddComponent<CircleCollider2D>();
            hit.isTrigger = true;
            if (sprite.sprite != null)
            {
                Bounds b = sprite.sprite.bounds;
                hit.radius = Mathf.Max(b.extents.x, b.extents.y) * 0.7f;
                hit.offset = b.center;
            }
            else
            {
                hit.radius = 10f / spriteScale;
                hit.offset = new Vector2(0f, 10f / spriteScale);
            }

            body = GetComponent<Rigidbody2D>();
            if (body == null)
                body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            Health health = GetComponent<Health>();
            if (health == null)
                health = gameObject.AddComponent<Health>();

            float barScale = Mathf.Abs(transform.localScale.y);
            if (barScale < 0.01f)
                barScale = 1f;

            Transform existingHp = transform.Find("HP");
            HealthBar bar;
            if (existingHp != null)
            {
                bar = existingHp.GetComponent<HealthBar>();
                if (bar == null)
                    bar = existingHp.gameObject.AddComponent<HealthBar>();
            }
            else
            {
                bar = new GameObject("HP").AddComponent<HealthBar>();
                bar.transform.SetParent(transform, false);
                existingHp = bar.transform;
            }

            existingHp.localScale = Vector3.one / barScale;
            existingHp.localPosition = new Vector3(0f, 14f / barScale, 0f);
            health.Init(stats.maxHealth);
            bar.Bind(health);
            health.Died += OnDied;

            direction = ((int)Mathf.Abs(transform.position.x) / 48) % 2 == 0 ? -1 : 1;
            nextShotTime = 0.6f;
        }

        void Update()
        {
            if (isDead || sprite == null)
                return;

            frameTime += Time.deltaTime;
            Sprite[] clip = attacking && attackFrames != null && attackFrames.Length > 0 ? attackFrames : walkFrames;
            if (clip != null && clip.Length > 0 && clip[0] != null)
            {
                float fps = attacking ? 12f : 8f;
                int index = (int)(frameTime * fps) % clip.Length;
                if (clip[index] != null)
                    sprite.sprite = clip[index];
            }

            sprite.flipX = direction < 0;
            if (attackTimer > 0f)
                attackTimer -= Time.deltaTime;
            else
                attacking = false;
        }

        void FixedUpdate()
        {
            if (body == null)
                return;

            bool grounded = IsGrounded();
            Vector2 velocity = body.linearVelocity;
            if (!grounded)
                velocity.y -= Gravity * Time.fixedDeltaTime;
            else if (velocity.y < 0f)
                velocity.y = 0f;

            if (isDead)
            {
                velocity.x = 0f;
                body.linearVelocity = velocity;
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            float dx = 999f;
            if (player != null)
                dx = player.transform.position.x - transform.position.x;

            float abs = Mathf.Abs(dx);
            bool sameBand = player == null || Mathf.Abs(player.transform.position.y - transform.position.y) < 48f;

            if (throwing && player != null && sameBand && abs < 190f && abs > 28f)
            {
                direction = dx >= 0f ? 1 : -1;
                velocity.x = 0f;
                TryThrow();
            }
            else if (!throwing && player != null && sameBand && abs < 120f)
            {
                direction = dx >= 0f ? 1 : -1;
                attacking = true;
                attackTimer = 0.35f;
                velocity.x = direction * Speed * 1.65f;
            }
            else
            {
                if (grounded && !HasFloorAhead())
                    direction *= -1;
                velocity.x = direction * Speed;
            }

            body.linearVelocity = velocity;
        }

        void TryThrow()
        {
            attacking = true;
            attackTimer = 0.4f;
            if (Time.time < nextShotTime)
                return;

            nextShotTime = Time.time + 1.6f;
            GameObject bulletObject = new GameObject("skeleton_throw");
            bulletObject.transform.position = transform.position + new Vector3(direction * 10f, 16f, 0f);
            Projectile bullet = bulletObject.AddComponent<Projectile>();
            bullet.direction = direction;
            bullet.shooter = "Enemy";
            bullet.damage = PlayerHurt.Portion(1, 2);
            bullet.speed = 220f;
            bullet.cooldown = 1.6f;
        }

        bool HasFloorAhead()
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(direction * 20f, 10f);
            return Physics2D.Raycast(origin, Vector2.down, 120f, Player.MapMask()).collider != null;
        }

        bool IsGrounded()
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 2f;
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 6f, Player.MapMask());
            if (hit.collider == null)
                return false;

            float gap = transform.position.y - hit.point.y;
            if (gap > 4f)
                return false;

            if (gap > 0.05f && body != null && body.linearVelocity.y <= 0.5f)
            {
                Vector3 pos = transform.position;
                pos.y = hit.point.y;
                transform.position = pos;
            }

            return true;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (isDead || other == null || !other.CompareTag("Player"))
                return;
            if (Time.time < nextHitTime)
                return;

            Health playerHealth = other.GetComponent<Health>();
            if (playerHealth == null || playerHealth.Current <= 0)
                return;

            if (throwing)
            {
                nextHitTime = Time.time + 1.2f;
                PlayerHurt.Hit(playerHealth, 1, 2);
                return;
            }

            if (!attacking)
                return;

            nextHitTime = Time.time + 1.05f;
            PlayerHurt.Hit(playerHealth, 1, 3);
        }

        void OnDied()
        {
            if (isDead)
                return;

            isDead = true;
            foreach (Collider2D col in GetComponents<Collider2D>())
                col.enabled = false;

            if (Home != null)
                Home.currentEnemies -= 1;

            StartCoroutine(DropCoin());
        }

        IEnumerator DropCoin()
        {
            yield return new WaitForSeconds(0.35f);
            if (Random.value <= 0.7f)
            {
                GameObject coin = new GameObject("moneta");
                coin.transform.position = transform.position + Vector3.up * 8f;
                Coin coinDrop = coin.AddComponent<Coin>();
                coinDrop.tossOnSpawn = true;
                coinDrop.registerWithCheckpoint = false;
            }
            else if (LetterBag.Instance != null)
            {
                GameObject drop = new GameObject("letter_drop");
                drop.transform.position = transform.position + Vector3.up * 10f;
                LetterPickup pickup = drop.AddComponent<LetterPickup>();
                pickup.letter = LetterBag.Instance.NextSpawnLetter();
                pickup.tossOnSpawn = true;
                pickup.registerWithCheckpoint = false;
            }
            Destroy(gameObject);
        }

        static Sprite[] LoadStrip(string resourceName)
        {
            Sprite[] strip = Resources.LoadAll<Sprite>("Sprites/" + resourceName);
            if (strip != null && strip.Length > 0 && strip[0] != null)
                return strip;
            return new Sprite[0];
        }
    }
}
