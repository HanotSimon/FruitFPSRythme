using TMPro;
using UnityEngine;

/// <summary>Tout en haut, discret : le titre de la musique et un trait qui avance jusqu'à la fin de la map.</summary>
public class SongProgress : NeonGraphic
{
    const float Width = 460f;

    /// <summary>De 0 (début) à 1 (fin de la map).</summary>
    public float progress;

    TextMeshProUGUI title;
    BeatmapData readMap;
    float startTime;
    float endTime = 1f;
    float drawn = -1f;

    public static SongProgress Create(Transform parent)
    {
        RectTransform area = HudKit.Area("Musique", parent, new Vector2(0.5f, 1f), new Vector2(0f, -20f));
        SongProgress view = Create<SongProgress>("Avancée", area);
        view.title = HudKit.Label("Titre", area, 17f, NeonStyle.TextDim);
        view.title.rectTransform.anchoredPosition = new Vector2(0f, -20f);
        return view;
    }

    void LateUpdate()
    {
        RhythmManager rhythm = RhythmManager.Instance;
        if (rhythm == null || rhythm.beatmap == null || GameStateManager.Instance == null)
            return;

        if (rhythm.beatmap != readMap)
            ReadMap(rhythm);

        progress = Mathf.InverseLerp(startTime, endTime, (float)rhythm.GetSongTime());
        if (Mathf.Abs(progress - drawn) < 0.0004f)
            return;

        drawn = progress;
        Redraw();
    }

    // La fin affichée est celle de la partie : quelques secondes après le dernier beat, ou la fin de la musique.
    void ReadMap(RhythmManager rhythm)
    {
        readMap = rhythm.beatmap;
        title.text = string.IsNullOrEmpty(readMap.songTitle) ? readMap.name : readMap.songTitle;

        float length = readMap.musicClip != null ? readMap.musicClip.length : 1f;
        MapData map = GameStateManager.Instance.Map;
        startTime = readMap.musicOffset;
        endTime = length;
        if (map != null && map.rules.end == MapEnd.AfterLastBeat && rhythm.Beats.Count > 0)
            endTime = Mathf.Min(length, rhythm.LastBeatTime + map.rules.endDelay);
    }

    protected override void Draw(NeonPen pen)
    {
        Vector2 left = new Vector2(-Width * 0.5f, 0f), right = new Vector2(Width * 0.5f, 0f);
        Vector2 now = Vector2.Lerp(left, right, progress);

        pen.Shadow(0.9f, 5f);
        pen.Line(left, right, 2f, NeonStyle.Fade(NeonStyle.TextDim, 0.45f));

        pen.Glow(7f, 0.5f);
        if (progress > 0.002f)
            pen.Line(left, now, 3f, NeonStyle.Pink);

        // Curseur en losange
        pen.Place(now, 45f);
        pen.CutRect(-4.5f, -4.5f, 9f, 9f, 0.5f);
        pen.Fill(NeonStyle.Text);
        pen.Place(Vector2.zero);
    }
}
