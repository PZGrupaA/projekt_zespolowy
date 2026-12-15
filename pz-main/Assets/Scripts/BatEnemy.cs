
using System.Collections;
using UnityEngine;

namespace Zaliczenie
{
    public class BatEnemy : MonoBehaviour
    {
        public float speed = 95f;
        public float patrolDistance = 90f;
        public float hoverAmplitude = 12f;
        public float hoverFrequency = 3.5f;
        public int contactDamage = 100;
        public float damageInterval = 1.0f;

        public Stats stats = new Stats
        {
            maxHealth = 120,
            defence = 5,
            attack = 10
        };

        SpriteRenderer sprite;
        Sprite[] flyFrames;

        Health health;

        float animTime;
        float startX;
        float startY;
        float spriteScale = 1f;
        float nextDamageTime;

        int direction = -1;
        bool isDead;

        void Awake()
        {
            tag = "Enemy";

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
                gameObject.layer = enemyLayer;

            // Sprite
            sprite = GetComponent<SpriteRenderer>();

            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();

            sprite.sortingOrder = 3;

            flyFrames = Resources.LoadAll<Sprite>("Sprites/Bat_idle");

            if (flyFrames == null || flyFrames.Length == 0)
                flyFrames = Resources.LoadAll<Sprite>("Sprites/Bat_front");

            if (flyFrames != null && flyFrames.Length > 0)
                sprite.sprite = flyFrames[0];
            else
                sprite.sprite = SpriteBank.LoadSingle("Bat_front");

            if (sprite.sprite != null)
            {
                spriteScale = 1f / sprite.sprite.pixelsPerUnit;

                transform.localScale = new Vector3(
                    spriteScale,
                    spriteScale,
                    1f
                );
            }

            // Collider
            CircleCollider2D circle = GetComponent<CircleCollider2D>();

            if (circle == null)
                circle = gameObject.AddComponent<CircleCollider2D>();

            circle.isTrigger = true;
            circle.radius = 10f / spriteScale;
            circle.offset = new Vector2(0f, 12f / spriteScale);

            // Rigidbody
            Rigidbody2D rb = GetComponent<Rigidbody2D>();

            if (rb == null)
                rb = gameObject.AddComponent<Rigidbody2D>();

            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;

            // Health
            health = GetComponent<Health>();

            if (health == null)
                health = gameObject.AddComponent<Health>();

            // Pasek HP
            Transform existingHP = transform.Find("HP");
            GameObject hpObject;

            if (existingHP == null)
            {
                hpObject = new GameObject("HP");
                hpObject.transform.SetParent(transform, false);
            }
            else
            {
                hpObject = existingHP.gameObject;
            }

            hpObject.transform.localPosition =
                new Vector3(0f, 22f / spriteScale, 0f);

            hpObject.transform.localScale =
                Vector3.one * spriteScale;

            HealthBar bar = hpObject.GetComponent<HealthBar>();

            if (bar == null)
                bar = hpObject.AddComponent<HealthBar>();

            health.Init(stats.maxHealth);
            bar.Bind(health);
            health.Died += OnDied;
        }

        void Start()
        {
            startX = transform.position.x;
            startY = transform.position.y;
        }

        void Update()
        {
            if (isDead)
                return;

            animTime += Time.deltaTime;

            // Animacja
            if (flyFrames != null && flyFrames.Length > 0)
            {
                sprite.sprite =
                    flyFrames[(int)(animTime * 14f) % flyFrames.Length];
            }

            // Patrol poziomy
            float nextX =
                transform.position.x + direction * speed * Time.deltaTime;

            if (nextX > startX + patrolDistance)
            {
                nextX = startX + patrolDistance;
                direction = -1;
            }
            else if (nextX < startX - patrolDistance)
            {
                nextX = startX - patrolDistance;
                direction = 1;
            }

            // Falowanie pionowe
            float nextY =
                startY + Mathf.Sin(animTime * hoverFrequency) * hoverAmplitude;

            transform.position = new Vector3(nextX, nextY, 0f);

            sprite.flipX = direction < 0;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (isDead || !other.CompareTag("Player") ||
                Time.time < nextDamageTime)
                return;

            Health playerHealth = other.GetComponent<Health>();

            if (playerHealth == null || playerHealth.Current <= 0)
                return;

            nextDamageTime = Time.time + damageInterval;

            playerHealth.DamageTaken(contactDamage);
        }

        void OnDied()
        {
            if (isDead)
                return;

            isDead = true;

            Collider2D col = GetComponent<Collider2D>();

            if (col != null)
                col.enabled = false;

            StartCoroutine(DropCoin());
        }

        IEnumerator DropCoin()
        {
            yield return new WaitForSeconds(0.25f);

            // Szansa 65% na upuszczenie litery
            if (Random.value <= 0.65f && LetterBag.Instance != null)
            {
                GameObject drop = new GameObject("letter_drop");

                drop.transform.position =
                    transform.position + Vector3.up * 8f;

                LetterPickup pickup = drop.AddComponent<LetterPickup>();

                pickup.letter = LetterBag.Instance.NextSpawnLetter();
                pickup.tossOnSpawn = true;
            }

            Destroy(gameObject);
        }
    }
}
