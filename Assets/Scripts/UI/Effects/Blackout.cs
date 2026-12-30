using DG.Tweening;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Blackout : MonoBehaviour
{
    public RawImage Image;

    public void SetAlphaToZero()
    {
        Image.color = new Color(Image.color.r, Image.color.g, Image.color.b, 0);
    }

    public void SetAlphaToOne()
    {
        Image.color = new Color(Image.color.r, Image.color.g, Image.color.b, 255.0f);
    }

    public IEnumerator FadeToAlpha(float alpha, float duration, bool destroyOnEnd = false)
    {
        Tween fadeTween = Image.DOFade(alpha, duration);
        while (fadeTween.IsActive()) yield return null;
        if (destroyOnEnd) Destroy(gameObject);
    }
}