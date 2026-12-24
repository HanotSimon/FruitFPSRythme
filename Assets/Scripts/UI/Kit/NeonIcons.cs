using UnityEngine;

/// <summary>Les icônes de l'interface. En ajouter une : un nom ici, et son dessin dans <see cref="NeonIcons"/>.</summary>
public enum UiIcon
{
    None,
    Play, Pause, Stop,
    Pencil, Copy, Trash, Save,
    Folder, Refresh, Undo, Redo,
    Dice, Gear, Home, Exit,
    Left, Right, Up, Down,
    Plus, Minus, Cross, Check,
    Star, Warning, Info, Question,
    Music, Speaker, Search, Lock,
    Move, Rotate, Scale, Grid, Magnet,
    Eye, Bolt, Skull, Fruit, Target,
    Cube, Clock, Mouse
}

/// <summary>Le dessin de chaque icône, sur une grille de 24 × 24 (0,0 en bas à gauche).</summary>
public static class NeonIcons
{
    public static void Draw(UiIcon icon, IconPen pen)
    {
        switch (icon)
        {
            case UiIcon.Play:
                pen.Fill(6, 3, 21, 12, 6, 21);
                break;
            case UiIcon.Pause:
                pen.Fill(5, 4, 9.5f, 4, 9.5f, 20, 5, 20);
                pen.Fill(14.5f, 4, 19, 4, 19, 20, 14.5f, 20);
                break;
            case UiIcon.Stop:
                pen.Fill(5, 5, 19, 5, 19, 19, 5, 19);
                break;

            case UiIcon.Pencil:
                pen.Loop(4, 4, 5, 9, 16, 20, 20, 16, 9, 5);
                pen.Line(13, 17, 17, 13);
                pen.Fill(3.5f, 3.5f, 4.5f, 7.5f, 7.5f, 4.5f);
                break;
            case UiIcon.Copy:
                pen.Loop(8, 3, 20, 3, 20, 16, 8, 16);
                pen.Line(5, 8, 4, 8, 4, 21, 16, 21, 16, 19.5f);
                break;
            case UiIcon.Trash:
                pen.Line(4, 18.5f, 20, 18.5f);
                pen.Line(9, 18.5f, 9.6f, 21, 14.4f, 21, 15, 18.5f);
                pen.Line(5.8f, 18.5f, 7, 3, 17, 3, 18.2f, 18.5f);
                pen.Line(10, 7, 9.8f, 14.5f);
                pen.Line(14, 7, 14.2f, 14.5f);
                break;
            case UiIcon.Save:
                pen.Loop(4, 4, 20, 4, 20, 16.5f, 16.5f, 20, 4, 20);
                pen.Line(8, 20, 8, 14.5f, 15, 14.5f, 15, 20);
                pen.Line(8, 4, 8, 9.5f, 16, 9.5f, 16, 4);
                break;

            case UiIcon.Folder:
                pen.Loop(3, 5, 21, 5, 21, 17, 11.5f, 17, 9.5f, 19.5f, 3, 19.5f);
                pen.Line(3, 13.5f, 21, 13.5f);
                break;
            case UiIcon.Refresh:
                pen.Arc(12, 12, 8, 35, -205);
                pen.Arc(12, 12, 8, 215, -205);
                pen.EraseDisc(19.5f, 16.5f, 2.5f);
                pen.EraseDisc(4.5f, 7.5f, 2.5f);
                pen.Fill(21.5f, 20.5f, 21.5f, 12.5f, 14, 14.5f);
                pen.Fill(2.5f, 3.5f, 2.5f, 11.5f, 10, 9.5f);
                break;
            case UiIcon.Undo:
                pen.Line(6, 14.5f, 14, 14.5f);
                pen.Arc(14, 9.5f, 5, 90, -180);
                pen.Line(14, 4.5f, 8, 4.5f);
                pen.Fill(2, 14.5f, 9.5f, 9, 9.5f, 20);
                break;
            case UiIcon.Redo:
                pen.Line(18, 14.5f, 10, 14.5f);
                pen.Arc(10, 9.5f, 5, 90, 180);
                pen.Line(10, 4.5f, 16, 4.5f);
                pen.Fill(22, 14.5f, 14.5f, 9, 14.5f, 20);
                break;

            case UiIcon.Dice:
                pen.Loop(4, 4, 20, 4, 20, 20, 4, 20);
                pen.Disc(8.3f, 15.7f, 1.7f);
                pen.Disc(15.7f, 15.7f, 1.7f);
                pen.Disc(12, 12, 1.7f);
                pen.Disc(8.3f, 8.3f, 1.7f);
                pen.Disc(15.7f, 8.3f, 1.7f);
                break;
            case UiIcon.Gear:
                pen.Width = 3.6f;
                for (int i = 0; i < 8; i++)
                {
                    float x = Mathf.Cos(i * Mathf.PI / 4f), y = Mathf.Sin(i * Mathf.PI / 4f);
                    pen.Line(12 + x * 6, 12 + y * 6, 12 + x * 8.4f, 12 + y * 8.4f);
                }
                pen.Width = 2f;
                pen.Disc(12, 12, 7);
                pen.EraseDisc(12, 12, 3.2f);
                break;
            case UiIcon.Home:
                pen.Line(2.5f, 11.5f, 12, 20.5f, 21.5f, 11.5f);
                pen.Line(5.5f, 11.5f, 5.5f, 3.5f, 18.5f, 3.5f, 18.5f, 11.5f);
                pen.Fill(10, 3.5f, 14, 3.5f, 14, 10, 10, 10);
                break;
            case UiIcon.Exit:
                pen.Line(13, 20, 4, 20, 4, 4, 13, 4);
                pen.Line(9, 12, 18, 12);
                pen.Fill(22, 12, 15.5f, 7, 15.5f, 17);
                break;

            case UiIcon.Left:
                pen.Fill(5, 12, 18, 4, 18, 20);
                break;
            case UiIcon.Right:
                pen.Fill(19, 12, 6, 4, 6, 20);
                break;
            case UiIcon.Up:
                pen.Fill(12, 19, 4, 6, 20, 6);
                break;
            case UiIcon.Down:
                pen.Fill(12, 5, 4, 18, 20, 18);
                break;

            case UiIcon.Plus:
                pen.Width = 3.2f;
                pen.Line(12, 4, 12, 20);
                pen.Line(4, 12, 20, 12);
                break;
            case UiIcon.Minus:
                pen.Width = 3.2f;
                pen.Line(4, 12, 20, 12);
                break;
            case UiIcon.Cross:
                pen.Width = 3f;
                pen.Line(5, 5, 19, 19);
                pen.Line(5, 19, 19, 5);
                break;
            case UiIcon.Check:
                pen.Width = 3.2f;
                pen.Line(4, 12, 9.5f, 6, 20.5f, 18);
                break;

            case UiIcon.Star:
                for (int i = 0; i < 5; i++)
                {
                    float a = (90 + i * 72) * Mathf.Deg2Rad;
                    float b = a + 36 * Mathf.Deg2Rad, c = a - 36 * Mathf.Deg2Rad;
                    pen.Fill(12, 11.5f,
                        12 + Mathf.Cos(c) * 4.6f, 11.5f + Mathf.Sin(c) * 4.6f,
                        12 + Mathf.Cos(a) * 10.5f, 11.5f + Mathf.Sin(a) * 10.5f,
                        12 + Mathf.Cos(b) * 4.6f, 11.5f + Mathf.Sin(b) * 4.6f);
                }
                pen.Disc(12, 11.5f, 3.6f);
                break;
            case UiIcon.Warning:
                pen.Loop(12, 20.5f, 2.5f, 4, 21.5f, 4);
                pen.Width = 2.4f;
                pen.Line(12, 15, 12, 10);
                pen.Disc(12, 7, 1.4f);
                break;
            case UiIcon.Info:
                pen.Arc(12, 12, 9);
                pen.Width = 2.4f;
                pen.Line(12, 7.5f, 12, 12.5f);
                pen.Disc(12, 16.2f, 1.5f);
                break;
            case UiIcon.Question:
                pen.Width = 2.8f;
                pen.Arc(12, 15.5f, 4.4f, 170, -215);
                pen.Line(14.9f, 12.2f, 12, 9.8f, 12, 8.4f);
                pen.Disc(12, 4.4f, 1.8f);
                break;

            case UiIcon.Music:
                pen.Disc(7, 5.5f, 3.2f);
                pen.Disc(17, 7.5f, 3.2f);
                pen.Line(9.2f, 5.5f, 9.2f, 18, 19.2f, 20.5f, 19.2f, 7.5f);
                pen.Fill(8.5f, 15, 19.8f, 17.8f, 19.8f, 21.2f, 8.5f, 18.4f);
                break;
            case UiIcon.Speaker:
                pen.Fill(3, 9, 7, 9, 7, 15, 3, 15);
                pen.Fill(6, 9.5f, 12.5f, 4, 12.5f, 20, 6, 14.5f);
                pen.Arc(12.5f, 12, 4, -45, 90);
                pen.Arc(12.5f, 12, 8, -45, 90);
                break;
            case UiIcon.Search:
                pen.Width = 2.6f;
                pen.Arc(10, 14, 6.2f);
                pen.Width = 3.4f;
                pen.Line(15, 9, 20, 4);
                break;
            case UiIcon.Lock:
                pen.Fill(5, 3, 19, 3, 19, 13, 5, 13);
                pen.Arc(12, 14, 4.8f, 0, 180);
                pen.Line(7.2f, 14, 7.2f, 12);
                pen.Line(16.8f, 14, 16.8f, 12);
                pen.EraseDisc(12, 8.5f, 1.7f);
                pen.EraseLine(12, 8, 12, 5.5f);
                break;

            case UiIcon.Move:
                pen.Line(12, 5, 12, 19);
                pen.Line(5, 12, 19, 12);
                pen.Fill(12, 22, 8.5f, 17.5f, 15.5f, 17.5f);
                pen.Fill(12, 2, 8.5f, 6.5f, 15.5f, 6.5f);
                pen.Fill(2, 12, 6.5f, 8.5f, 6.5f, 15.5f);
                pen.Fill(22, 12, 17.5f, 8.5f, 17.5f, 15.5f);
                break;
            case UiIcon.Rotate:
                pen.Width = 2.4f;
                pen.Arc(12, 11, 8, 60, -290);
                pen.EraseDisc(16.5f, 18.5f, 2.4f);
                pen.Fill(9.5f, 18.5f, 17, 14, 17, 23);
                break;
            case UiIcon.Scale:
                pen.Line(6, 6, 18, 18);
                pen.Fill(21, 21, 13, 21, 21, 13);
                pen.Fill(3, 3, 11, 3, 3, 11);
                break;
            case UiIcon.Grid:
                pen.Loop(4, 4, 20, 4, 20, 20, 4, 20);
                pen.Line(9.33f, 4, 9.33f, 20);
                pen.Line(14.66f, 4, 14.66f, 20);
                pen.Line(4, 9.33f, 20, 9.33f);
                pen.Line(4, 14.66f, 20, 14.66f);
                break;
            case UiIcon.Magnet:
                pen.Width = 4.6f;
                pen.Arc(12, 10, 6, 180, 180);
                pen.Line(6, 10, 6, 19);
                pen.Line(18, 10, 18, 19);
                pen.Width = 1.6f;
                pen.EraseLine(2, 15.5f, 9, 15.5f);
                pen.EraseLine(15, 15.5f, 22, 15.5f);
                break;

            case UiIcon.Eye:
                pen.Arc(12, 5.5f, 11, 36, 108);
                pen.Arc(12, 18.5f, 11, 216, 108);
                pen.Disc(12, 12, 3.3f);
                break;
            case UiIcon.Bolt:
                pen.Fill(14.5f, 22, 5, 10.5f, 11, 10.5f);
                pen.Fill(14.5f, 22, 11, 10.5f, 13, 13.5f);
                pen.Fill(9.5f, 2, 19, 13.5f, 13, 13.5f);
                pen.Fill(9.5f, 2, 13, 13.5f, 11, 10.5f);
                // Recouvre les jointures entre les triangles.
                pen.Width = 1.2f;
                pen.Line(14f, 20.5f, 11.4f, 10.8f, 12.6f, 13.2f, 10f, 3.5f);
                break;
            case UiIcon.Skull:
                pen.Disc(12, 14, 8);
                pen.Fill(7.5f, 3, 16.5f, 3, 16.5f, 9, 7.5f, 9);
                pen.EraseDisc(8.8f, 12.8f, 2.2f);
                pen.EraseDisc(15.2f, 12.8f, 2.2f);
                pen.Width = 1.3f;
                pen.EraseLine(12, 9.6f, 12, 8.4f);
                pen.EraseLine(10.3f, 6, 10.3f, 2);
                pen.EraseLine(13.7f, 6, 13.7f, 2);
                break;
            case UiIcon.Fruit:
                pen.Disc(9, 9.5f, 6);
                pen.Disc(15, 9.5f, 6);
                pen.Line(12, 14, 13, 20);
                pen.Fill(13, 18, 20, 21.5f, 18, 16.5f);
                pen.Width = 1.6f;
                pen.EraseLine(6.2f, 11.5f, 7.6f, 13);
                break;
            case UiIcon.Target:
                pen.Arc(12, 12, 7);
                pen.Line(12, 22, 12, 15.5f);
                pen.Line(12, 2, 12, 8.5f);
                pen.Line(2, 12, 8.5f, 12);
                pen.Line(22, 12, 15.5f, 12);
                break;

            case UiIcon.Cube:
                pen.Loop(12, 21.5f, 3.5f, 17, 3.5f, 7, 12, 2.5f, 20.5f, 7, 20.5f, 17);
                pen.Line(3.5f, 17, 12, 12.3f, 20.5f, 17);
                pen.Line(12, 12.3f, 12, 2.5f);
                break;
            case UiIcon.Clock:
                pen.Arc(12, 12, 9);
                pen.Line(12, 17.5f, 12, 12, 16, 9.5f);
                break;
            case UiIcon.Mouse:
                pen.Arc(12, 15, 6, 0, 180);
                pen.Arc(12, 9, 6, 180, 180);
                pen.Line(6, 15, 6, 9);
                pen.Line(18, 15, 18, 9);
                pen.Line(12, 17.5f, 12, 13.5f);
                break;
        }
    }
}
