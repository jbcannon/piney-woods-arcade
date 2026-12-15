using UnityEngine;

[CreateAssetMenu(fileName = "DeerSpriteLibrary", menuName = "DeerHunt/Sprite Library")]
public class DeerSpriteLibrary : ScriptableObject
{
    [Header("Idle Sprites")]
    public Sprite fawnIdle;
    public Sprite doeIdle;
    public Sprite matureDoeIdle;
    public Sprite buttonBuckIdle;
    public Sprite youngBuckIdle;
    public Sprite matureBuckIdle;

    [Header("Head Up Sprites")]
    public Sprite fawnHeadUp;
    public Sprite doeHeadUp;
    public Sprite matureDoeHeadUp;
    public Sprite buttonBuckHeadUp;
    public Sprite youngBuckHeadUp;
    public Sprite matureBuckHeadUp;

    [Header("Dead Sprites")]
    public Sprite fawnDead;
    public Sprite doeDead;
    public Sprite maturoDoeDead;
    public Sprite buttonBuckDead;
    public Sprite youngBuckDead;
    public Sprite matureBuckDead;

    public Sprite GetIdle(DeerController.DeerType type)
    {
        return type switch
        {
            DeerController.DeerType.Fawn => fawnIdle,
            DeerController.DeerType.Doe => doeIdle,
            DeerController.DeerType.MatureDoe => matureDoeIdle,
            DeerController.DeerType.ButtonBuck => buttonBuckIdle,
            DeerController.DeerType.YoungBuck => youngBuckIdle,
            DeerController.DeerType.MatureBuck => matureBuckIdle,
            _ => doeIdle
        };
    }

    public Sprite GetHeadUp(DeerController.DeerType type)
    {
        return type switch
        {
            DeerController.DeerType.Fawn => fawnHeadUp,
            DeerController.DeerType.Doe => doeHeadUp,
            DeerController.DeerType.MatureDoe => matureDoeHeadUp,
            DeerController.DeerType.ButtonBuck => buttonBuckHeadUp,
            DeerController.DeerType.YoungBuck => youngBuckHeadUp,
            DeerController.DeerType.MatureBuck => matureBuckHeadUp,
            _ => doeHeadUp
        };
    }

    public Sprite GetDead(DeerController.DeerType type)
    {
        return type switch
        {
            DeerController.DeerType.Fawn => fawnDead,
            DeerController.DeerType.Doe => doeDead,
            DeerController.DeerType.MatureDoe => maturoDoeDead,
            DeerController.DeerType.ButtonBuck => buttonBuckDead,
            DeerController.DeerType.YoungBuck => youngBuckDead,
            DeerController.DeerType.MatureBuck => matureBuckDead,
            _ => doeDead
        };
    }
}