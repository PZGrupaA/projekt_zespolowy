using UnityEngine;

namespace Zaliczenie
{
    public class Checkpoint : MonoBehaviour
    {
        public string checkpointId;
        public bool lit;

        SpriteRenderer sprite;
        SpriteRenderer flame;
        Sprite[] torchFrames;
        float animTime;

        void Awake()
        {
            if (string.IsNullOrEmpty(checkpointId))
                checkpointId = "torch_" + Mathf.RoundToInt(transform.position.x);

            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 2;

            torchFrames = SpriteBank.SliceHorizontal("Pochodnia_001", 16, 16);
            if (torchFrames.Length > 0)
                sprite.sprite = torchFrames[0];
            else
                sprite.sprite = SpriteBank.LoadSingle("Pochodnia_001");

            CircleCollider2D trigger = GetComponent<CircleCollider2D>();
            if (trigger == null)
                trigger = gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 22f;

            flame = MakeFlame();
            flame.enabled = false;
            ApplyVisual();
        }

        SpriteRenderer MakeFlame()
        {
            GameObject child = new GameObject("flame");
            child.transform.SetParent(transform, false);
            child.transform.localPosition = new Vector3(0f, 14f, 0f);
            child.transform.localScale = Vector3.one * 0.55f;

            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteBank.LoadSingle("fireball2");
            renderer.sortingOrder = 3;
            return renderer;
        }

        void Update()
        {
            if (!lit || sprite == null || torchFrames == null || torchFrames.Length == 0)
                return;

            animTime += Time.deltaTime;
            int index = (int)(animTime * 10f) % torchFrames.Length;
            if (torchFrames[index] != null)
                sprite.sprite = torchFrames[index];
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (lit || other == null || !other.CompareTag("Player"))
                return;

            Activate();
        }

        public void Activate()
        {
            lit = true;
            ApplyVisual();
            if (CheckpointManager.Instance != null)
                CheckpointManager.Instance.SaveAt(this);
        }

        void ApplyVisual()
        {
            if (sprite != null)
            {
                sprite.color = lit ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
            }

            if (flame != null)
                flame.enabled = lit;
        }
    }
}
