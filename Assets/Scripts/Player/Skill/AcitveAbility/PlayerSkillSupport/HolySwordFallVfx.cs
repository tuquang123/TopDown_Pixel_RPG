using System.Collections;
using UnityEngine;

public class HolySwordFallVfx : MonoBehaviour
{
    [SerializeField] private Texture2D spriteSheet;
    [SerializeField] private int frameWidth = 104;
    [SerializeField] private int frameHeight = 112;
    [SerializeField] private int frameCount = 14;
    [SerializeField] private float frameDuration = 0.06f;
    [SerializeField] private Vector2 pivot = new(0.5f, 100f / 112f);

    private IEnumerator Start()
    {
        if (spriteSheet == null)
        {
            Destroy(gameObject);
            yield break;
        }

        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = gameObject.AddComponent<SpriteRenderer>();

        for (int frame = 0; frame < frameCount; frame++)
        {
            int x = (frame % 8) * frameWidth;
            int row = frame / 8;
            int y = spriteSheet.height - ((row + 1) * frameHeight);
            renderer.sprite = Sprite.Create(spriteSheet, new Rect(x, y, frameWidth, frameHeight), pivot, 100f);
            yield return new WaitForSeconds(frameDuration);
        }

        Destroy(gameObject);
    }
}
