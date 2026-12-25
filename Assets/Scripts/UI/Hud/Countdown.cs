using UnityEngine;

/// <summary>
/// Le départ : 3, 2, 1, puis un mot qui claque juste avant la première note.
/// Suit l'horloge de la musique, donc une pause l'arrête aussi.
/// </summary>
public class Countdown : MonoBehaviour
{
    // Trois chiffres et un mot se partagent le temps avant la musique.
    const int Steps = 4;

    static readonly string[] Words =
    {
        "À FOND !", "PRESSE-LES !", "MONTE LE SON !", "QUE ÇA GICLE !", "ENVOIE LE JUS !"
    };

    PopText number;
    PopText word;
    WordSparks sparks;
    int step = -1;

    public static Countdown Create(Transform parent)
    {
        // Au-dessus des cercles : les premiers beats arrivent parfois avant la fin du compte.
        RectTransform area = HudKit.Area("Compte à rebours", parent, new Vector2(0.5f, 0.5f), new Vector2(0f, 262f));
        Countdown view = area.gameObject.AddComponent<Countdown>();
        view.sparks = NeonGraphic.Create<WordSparks>("Éclats", area);
        view.number = new PopText(HudKit.Title("Chiffre", area, 200f, NeonStyle.Text));
        view.word = new PopText(HudKit.Title("Mot", area, 118f, NeonStyle.Gold));
        return view;
    }

    void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        number.Tick(dt);
        word.Tick(dt);

        AnnounceEmptyArena();

        RhythmManager rhythm = RhythmManager.Instance;
        if (step >= Steps || rhythm == null || rhythm.beatmap == null || GameStateManager.Instance == null)
            return;

        float length = (float)rhythm.timeBeforeStart / Steps;
        float left = rhythm.beatmap.musicOffset - (float)rhythm.GetSongTime();
        if (length < 0.05f || left <= 0f)
        {
            step = Steps;
            return;
        }

        int now = Mathf.Clamp(Steps - Mathf.CeilToInt(left / length), 0, Steps - 1);
        if (now == step)
            return;

        step = now;
        if (step < Steps - 1)
            ShowNumber(Steps - 1 - step, length);
        else
            ShowWord(Words[Random.Range(0, Words.Length)]);
    }

    // Nombre de fruits limité et tous éclatés : on le dit, sinon l'arène vide ressemble à une panne.
    void AnnounceEmptyArena()
    {
        if (emptied || step < Steps || !EnemyDirector.AllCleared || GameStateManager.Instance == null
            || GameStateManager.Instance.Current != GameStateManager.State.Playing)
            return;

        emptied = true;
        ShowWord("TOUS PRESSÉS !");
    }

    bool emptied;

    void ShowNumber(int value, float length)
    {
        Color color = value == 3 ? NeonStyle.Cyan : value == 2 ? NeonStyle.Violet : NeonStyle.Pink;
        HudKit.SetNumber(number.Text, value);
        number.Text.color = Color.Lerp(color, Color.white, 0.35f);
        number.Show(Vector2.zero, Vector2.zero, length * 0.96f, 2.1f);

        sparks.Play(Vector2.zero, new Vector2(62f, 84f), color, 1.3f);
        Sfx.Play(SoundId.CountTick, 1f, 1f + 0.06f * (Steps - 1 - value));
    }

    void ShowWord(string text)
    {
        number.Hide();
        word.Text.text = text;
        word.Show(Vector2.zero, Vector2.zero, 0.95f, 2.4f, 3f);

        sparks.Play(Vector2.zero, new Vector2(text.Length * 27f, 54f), NeonStyle.Gold, 2f);
        Sfx.Play(SoundId.CountGo);
        Fx.ScreenFlash(NeonStyle.Gold, 0.14f, 0.35f);
        Fx.Punch(-5f, 0.35f);
    }
}
