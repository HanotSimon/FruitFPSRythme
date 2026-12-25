using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un geste continu sur la sélection (tirer une poignée, glisser un objet) : il repart toujours de l'état de départ,
/// ne fait qu'une étape dans l'historique, et peut s'annuler avec Échap.
/// </summary>
public class SelectionEdit
{
    /// <summary>Un objet tel qu'il était au début du geste.</summary>
    public class Item
    {
        public int uid;
        public CatalogEntry entry;
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 scale;
    }

    // CreatorSession sépare deux changements espacés de 0,8 s : on se rappelle à lui avant, même si la souris ne bouge plus.
    const float KeepAliveSeconds = 0.4f;
    static int counter;

    public readonly List<Item> items = new List<Item>();
    readonly string label;
    readonly string key;
    float lastChange;

    public bool Changed { get; private set; }
    public bool Single => items.Count == 1;

    public SelectionEdit(string action)
    {
        foreach (MapObject o in CreatorSession.SelectedObjects())
        {
            CatalogEntry entry = CreatorSession.EntryOf(o);
            if (entry != null && entry.prefab != null)
                items.Add(new Item { uid = o.uid, entry = entry, position = o.position, rotation = o.rotation, scale = o.scale });
        }

        label = items.Count == 1 ? action + " : " + items[0].entry.Label : action + " " + items.Count + " objets";
        key = "geste" + ++counter;
        CreatorSession.EndChange();
    }

    /// <summary>Applique une transformation, à partir de l'état de départ de chaque objet.</summary>
    public void Apply(Action<MapObject, Item> edit)
    {
        Changed = true;
        lastChange = Time.unscaledTime;
        CreatorSession.Change(label, () =>
        {
            foreach (Item item in items)
            {
                MapObject o = CreatorSession.Find(item.uid);
                if (o == null)
                    continue;
                edit(o, item);
                o.position = PlacementAim.Clean(o.position);
                o.rotation = PlacementAim.CleanAngles(o.rotation);
            }
        }, key);
    }

    /// <summary>À appeler à chaque image du geste.</summary>
    public void KeepAlive()
    {
        if (!Changed || Time.unscaledTime - lastChange < KeepAliveSeconds)
            return;
        lastChange = Time.unscaledTime;
        CreatorSession.Change(label, () => { }, key);
    }

    public void Finish()
    {
        CreatorSession.EndChange();
    }

    public void Cancel()
    {
        CreatorSession.EndChange();
        if (Changed)
            CreatorSession.Undo();
    }
}
