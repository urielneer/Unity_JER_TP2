using System.Collections.Generic;
using UnityEngine;

// ============================================================================================ //
//  Referencias de un prefab de UI                                                              //
// ============================================================================================ //
//  Va en la raiz de cada prefab de Resources/CowboyUI. Guarda, por nombre, los elementos que   //
//  el codigo necesita (textos, botones, imagenes). Asi el prefab se puede editar libremente en //
//  el Inspector (mover, cambiar colores o fuentes) y el codigo los sigue encontrando.          //
// ============================================================================================ //
public class UIRefs : MonoBehaviour
{
    [System.Serializable]
    public struct Entry
    {
        public string Key;
        public Object Value;
    }

    [SerializeField] private List<Entry> _entries = new List<Entry>();

    public T Get<T>(string Str_Key) where T : Object
    {
        foreach (Entry E in _entries)
            if (E.Key == Str_Key) return E.Value as T;
        Debug.LogWarning($"[UI] El prefab '{name}' no tiene la referencia '{Str_Key}'");
        return null;
    }

    public void Set(string Str_Key, Object Obj_Value)
    {
        for (int i = 0; i < _entries.Count; i++)
            if (_entries[i].Key == Str_Key) { _entries[i] = new Entry { Key = Str_Key, Value = Obj_Value }; return; }
        _entries.Add(new Entry { Key = Str_Key, Value = Obj_Value });
    }
}
