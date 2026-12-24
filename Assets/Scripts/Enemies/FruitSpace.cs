using UnityEngine;

/// <summary>
/// Trouve de la place pour un fruit : jamais dans un mur, jamais dans le vide, jamais sur le joueur.
/// Sert aux apparitions et aux fruits qui se relèvent.
/// </summary>
public static class FruitSpace
{
    static readonly Collider[] Overlaps = new Collider[16];

    /// <summary>Encombrement d'un fruit debout, en mètres.</summary>
    public struct Size
    {
        public float radius;
        public float height;
        /// <summary>Écart entre les pieds du modèle et le bas de son collider.</summary>
        public float footGap;

        public static Size Of(GameObject fruit)
        {
            CapsuleCollider capsule = fruit.GetComponent<CapsuleCollider>();
            if (capsule == null)
                return new Size { radius = 1.2f, height = 6f, footGap = 0f };

            Vector3 scale = fruit.transform.localScale;
            float height = Mathf.Max(capsule.height, capsule.radius * 2f) * scale.y;
            return new Size
            {
                radius = capsule.radius * Mathf.Max(scale.x, scale.z),
                height = height,
                footGap = Mathf.Max(0f, height * 0.5f - capsule.center.y * scale.y)
            };
        }
    }

    /// <summary>Le sol sous un point. Faux dans le vide, sur une pente trop raide ou sur la tête du joueur.</summary>
    public static bool Ground(Vector3 from, float depth, out Vector3 point)
    {
        point = from;
        if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, depth, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            return false;

        if (hit.normal.y < 0.65f || hit.collider is CharacterController)
            return false;

        point = hit.point;
        return true;
    }

    /// <summary>Un fruit debout à cet endroit ne touche aucun décor.</summary>
    public static bool IsFree(Vector3 ground, Size size)
    {
        // Le bas est relevé : un sol pas tout à fait plat ne compte pas comme un mur.
        float radius = size.radius * 0.9f;
        Vector3 bottom = ground + Vector3.up * (radius + 0.45f);
        Vector3 top = ground + Vector3.up * Mathf.Max(radius + 0.5f, size.height - radius);

        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, Overlaps, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (!(Overlaps[i] is CharacterController))
                return false;
        }

        return true;
    }

    /// <summary>Rien du décor entre deux points (le joueur ne compte pas comme un obstacle).</summary>
    public static bool Clear(Vector3 from, Vector3 to)
    {
        return !Physics.Linecast(from, to, out RaycastHit hit, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore)
               || hit.collider is CharacterController;
    }

    /// <summary>Hauteur libre au-dessus d'un fruit posé là, jusqu'à « wanted » mètres.</summary>
    public static float Headroom(Vector3 ground, Size size, float wanted)
    {
        float radius = size.radius * 0.85f;
        Vector3 from = ground + Vector3.up * Mathf.Max(radius + 0.5f, size.height - radius);
        if (Physics.SphereCast(from, radius, Vector3.up, out RaycastHit hit, wanted, JuiceFx.EnvironmentMask, QueryTriggerInteraction.Ignore))
            return Mathf.Max(0f, hit.distance - 0.2f);
        return wanted;
    }

    /// <summary>Un endroit où apparaître, au hasard dans un cercle.</summary>
    /// <param name="throughWalls">Accepte les endroits séparés du centre par un mur.</param>
    public static bool FindSpawn(Vector3 center, float radius, Size size, bool throughWalls, out Vector3 ground)
    {
        bool found = false;
        float bestScore = float.MinValue;
        ground = center;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 place = center + new Vector3(offset.x, 0f, offset.y);

            if (!Ground(place + Vector3.up * 3f, 40f, out Vector3 point) || !IsFree(point, size))
                continue;
            if (!throughWalls && !Clear(center + Vector3.up * 2.5f, new Vector3(place.x, center.y + 2.5f, place.z)))
                continue;

            // Parmi les places possibles : loin du joueur, et pas sur un autre fruit.
            float score = Random.value * 0.5f;
            PlayerController player = PlayerController.Instance;
            if (player != null)
                score += Mathf.Min(1f, Flat(player.transform.position - point).magnitude / FruitTuning.Instance.minPlayerDistance) * 3f;

            foreach (FruitEnemy other in EnemyDirector.All)
            {
                float distance = Flat(other.transform.position - point).magnitude;
                score -= Mathf.Clamp01(1f - distance / (other.Radius + size.radius + 1f)) * 2f;
            }

            if (score > bestScore)
            {
                bestScore = score;
                ground = point;
                found = true;
            }

            if (score >= 3f)
                break;
        }

        return found;
    }

    /// <summary>L'endroit le plus proche où un fruit couché peut se remettre debout.</summary>
    public static bool FindStand(Vector3 center, Size size, out Vector3 ground)
    {
        for (int ring = 0; ring < 4; ring++)
        {
            int directions = ring == 0 ? 1 : 8;
            for (int i = 0; i < directions; i++)
            {
                Vector3 place = center + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * (ring * 1.6f);
                if (ring > 0 && !Clear(center, place))
                    continue;

                if (Ground(place + Vector3.up * 0.5f, 9f, out ground) && IsFree(ground, size))
                    return true;
            }
        }

        ground = center;
        return false;
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
