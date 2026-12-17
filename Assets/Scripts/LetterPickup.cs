using UnityEngine;

namespace Zaliczenie
{
    public class LetterPickup : MonoBehaviour
    {
        public char letter = 'A';
        public bool tossOnSpawn = false;
        public string pickupId;
        public bool registerWithCheckpoint = true;

        Vector3 origin;
        bool settled;
        bool collected;

        void Start()
        {
            if (letter == '\0' && LetterBag.Instance != null)
                letter = LetterBag.Instance.NextSpawnLetter();

            origin = transform.position;

            if (string.IsNullOrEmpty(pickupId))
                pickupId = "letter_" + letter + "_" + Mathf.RoundToInt(origin.x) + "_" + Mathf.RoundToInt(origin.y);

            if (registerWithCheckpoint && CheckpointManager.Instance != null)
                CheckpointManager.Instance.RegisterPickup(pickupId, origin, true, letter, gameObject);

            GameObject tile = new GameObject("tile");
            tile.transform.SetParent(transform, false);
            tile.transform.localScale = new Vector3(24f, 28f, 1f);
            SpriteRenderer plate = tile.AddComponent<SpriteRenderer>();
            plate.sprite = SpriteBank.Solid(Color.white);
            plate.color = new Color(0.18f, 0.10f, 0.28f, 1f);
            plate.sortingOrder = 15;

            GameObject glyph = new GameObject("glyph");
            glyph.transform.SetParent(transform, false);
            glyph.transform.localPosition = new Vector3(0f, 0f, -0.1f);
            glyph.transform.localScale = Vector3.one * 18f;
            SpriteRenderer glyphRenderer = glyph.AddComponent<SpriteRenderer>();
            glyphRenderer.sprite = SpriteBank.MakeGlyphSprite(letter);
            glyphRenderer.color = new Color(1f, 0.92f, 0.4f, 1f);
            glyphRenderer.sortingOrder = 16;

            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = !tossOnSpawn;
            circle.radius = 16f;

            if (tossOnSpawn)
            {
                Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
                body.gravityScale = 1f;
                body.freezeRotation = true;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                float throwX = Random.Range(-75f, 75f);
                float throwY = Random.Range(140f, 190f);
                body.AddForce(new Vector2(throwX, throwY), ForceMode2D.Impulse);
            }
            else
            {
                settled = true;
            }
        }

        void Update()
        {
            if (tossOnSpawn && !settled)
            {
                Rigidbody2D body = GetComponent<Rigidbody2D>();
                if (body != null && body.linearVelocity.sqrMagnitude < 4f && transform.position.y <= 32f)
                {
                    Destroy(body);
                    Collider2D col = GetComponent<Collider2D>();
                    if (col != null)
                        col.isTrigger = true;
                    origin = transform.position;
                    settled = true;
                }
                return;
            }

            float bob = Mathf.Sin(Time.time * 3f + origin.x * 0.01f) * 4f;
            transform.position = origin + new Vector3(0f, bob, 0f);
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
            if (LetterBag.Instance == null)
                return;

            collected = true;

            if (!LetterBag.Instance.TryAdd(letter))
            {
                GameData.AddExtraLetter(1);
                GameData.AddScore(GameData.ExtraLetterScore);
            }
            else
            {
                GameData.AddScore(10);
            }

            if (CheckpointManager.Instance != null)
                CheckpointManager.Instance.NotifyCollected(pickupId);

            Destroy(gameObject);
        }
    }
}
