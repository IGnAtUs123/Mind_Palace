using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KomnataPamyati
{
    // Висит на префабе предмета (кнопка с дочерним Text)
    public class ItemView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image picture;
        public Text caption;
        public bool Hovered { get; private set; }
        public Action Clicked;

        void Awake() { GetComponent<Button>().onClick.AddListener(() => { if (Clicked != null) Clicked(); }); }
        public void OnPointerEnter(PointerEventData e) { Hovered = true; }
        public void OnPointerExit(PointerEventData e) { Hovered = false; }
    }
}
