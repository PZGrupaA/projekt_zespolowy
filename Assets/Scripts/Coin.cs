using UnityEngine;

namespace Zaliczenie
{
    public class Coin : MonoBehaviour
    {
        public bool tossOnSpawn = true;
        public string pickupId;
        public bool registerWithCheckpoint = true;

        Sprite[] frames;
        SpriteRenderer sprite;
        float time;
        Vector3 origin;
        bool collected;

        void Awake()
        {
            sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 2;

            frames = SpriteBank.SliceHorizontal("Monetka_002", 32, 32);
            if (frames.Length == 0)
            {
                Sprite single = SpriteBank.LoadSingle("monetka");
                frames = single != null ? new[] { single } : new Sprite[0];
            }

            if (frames.Length > 0)
                sprite.sprite = frames[0];

            origin = transform.position;
            if (string.IsNullOrEmpty(pickupId))
                pickupId = "coin_" + Mathf.RoundToInt(origin.x) + "_" + Mathf.RoundToInt(origin.y);

            if (registerWithCheckpoint && !tossOnSpawn && CheckpointManager.Instance != null)
                CheckpointManager.Instance.RegisterPickup(pickupId, origin, false, '\0', gameObject);

            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 10f;
            circle.isTrigger = !tossOnSpawn;

            Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            if (tossOnSpawn)
            {
                body.gravityScale = 1f;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                float throwX = Random.Range(-100f, 100f);
                float throwY = Random.Range(120f, 160f);
                body.AddForce(new Vector2(throwX, throwY), ForceMode2D.Impulse);
            }
            else
            {
                body.bodyType = RigidbodyType2D.Kinematic;
            }
        }

        void Update()
        {
            if (frames.Length == 0)
                return;

            time += Time.deltaTime;
            sprite.sprite = frames[(int)(time * 10f) % frames.Length];
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            TryCollect(collision.collider);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            TryCollect(other);
        }

        void TryCollect(Collider2D other)
        {
            if (collected || other == null || !other.CompareTag("Player"))
                return;

            collected = true;
            GameData.AddCoins(1);
            GameData.AddScore(5);

            if (CheckpointManager.Instance != null)
                CheckpointManager.Instance.NotifyCollected(pickupId);

            Destroy(gameObject);
        }
    }
}
