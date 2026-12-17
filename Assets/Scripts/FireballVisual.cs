using UnityEngine;

namespace Zaliczenie
{
    public class FireballVisual : MonoBehaviour
    {
        const float OffsetX = 18f;
        const float OffsetY = 16f;

        Player player;
        SpriteRenderer sprite;
        float baseScale = 0.35f;
        float shownAlpha = 1f;

        void Awake()
        {
            player = GetComponentInParent<Player>();
            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = SpriteBank.LoadSingle("fireball2");
            sprite.sortingOrder = 3;
            transform.SetParent(null, true);
        }

        void LateUpdate()
        {
            if (player == null)
            {
                Destroy(gameObject);
                return;
            }

            float side = player.Facing >= 0 ? 1f : -1f;
            transform.position = player.transform.position + new Vector3(side * OffsetX, OffsetY, 0f);
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one * baseScale;
            sprite.flipX = side < 0f;

            bool ready = player.CanShoot;
            float target = ready ? 1f : 0f;
            shownAlpha = Mathf.MoveTowards(shownAlpha, target, Time.unscaledDeltaTime * 6f);
            Color color = sprite.color;
            color.a = shownAlpha;
            sprite.color = color;
            sprite.enabled = shownAlpha > 0.02f;
        }
    }
}
