using UnityEngine;
using UnityEngine.EventSystems;

namespace BG_Library.Common
{
	public class UIDragHandler : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
	{
		private RectTransform rectTransform;
		private Canvas canvas;

		private void Awake()
		{
			rectTransform = GetComponent<RectTransform>();
			// Tìm canvas cha gần nhất
			canvas = GetComponentInParent<Canvas>();
		}

		public void OnPointerDown(PointerEventData eventData)
		{
			// Có thể dùng để xử lý gì đó khi bắt đầu nhấn
		}

		public void OnBeginDrag(PointerEventData eventData)
		{
			// Có thể dùng để xử lý hiệu ứng bắt đầu kéo
		}

		public void OnDrag(PointerEventData eventData)
		{
			if (canvas == null) return;
			// Di chuyển object theo con trỏ chuột (dựa vào hệ quy chiếu của canvas)
			rectTransform.anchoredPosition += eventData.delta / canvas.scaleFactor;
		}

		public void OnEndDrag(PointerEventData eventData)
		{
			// Có thể dùng để xử lý hiệu ứng sau khi thả
		}
	}
}