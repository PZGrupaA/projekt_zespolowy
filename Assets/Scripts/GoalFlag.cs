using UnityEngine;

namespace Zaliczenie
{
    public class GoalFlag : MonoBehaviour
    {
        [Tooltip("Coins required to finish (together with the word)")]
        public int requiredCoins = 10;

        static float ignoreUntil;

        public static void IgnoreTriggersFor(float seconds)
        {
            ignoreUntil = Time.unscaledTime + Mathf.Max(0.1f, seconds);
        }

        public static bool IsIgnoring => Time.unscaledTime < ignoreUntil;

        void Reset()
        {
            requiredCoins = LevelLayout.DefaultRequiredCoins;
        }

        void Awake()
        {
            BoxCollider2D trigger = gameObject.GetComponent<BoxCollider2D>();
            if (trigger == null)
                trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = Vector2.one;
            trigger.offset = Vector2.zero;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            TryOpen(other);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (IsIgnoring)
                return;
            TryOpen(other);
        }

        void TryOpen(Collider2D other)
        {
            if (IsIgnoring)
                return;
            if (other == null || !other.CompareTag("Player"))
                return;

            Hud hud = Object.FindAnyObjectByType<Hud>();
            if (hud != null)
                hud.OpenRiddleAtFinish(requiredCoins);
        }

        public static void PushPlayerAwayFromPortal(float distance = 48f)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;

            Vector3 pos = player.transform.position;
            pos.x -= distance;
            player.transform.position = pos;

            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body != null)
                body.linearVelocity = new Vector2(-80f, body.linearVelocity.y);

            IgnoreTriggersFor(1.5f);
        }
    }
}
