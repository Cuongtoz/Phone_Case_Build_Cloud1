using UnityEngine;
using UnityEngine.Events;

namespace BG_Library.Common
{
	public class TripleTapDetector : MonoBehaviour
    {
    	public UnityEvent onTripleTap; // Cho phép kéo hàm vào từ Editor
    
    	private int tapCount = 0;
    	private float lastTapTime = 0f;
    	private float tapThreshold = 0.5f; // Thời gian tối đa giữa các lần tap
    
    	void Update()
    	{
    		if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
    		{
    			Vector2 touchPosition = Input.GetTouch(0).position;
    			if (IsTopRightCorner(touchPosition))
    			{
    				HandleTap();
    			}
    		}
    #if UNITY_EDITOR || UNITY_STANDALONE
    		if (Input.GetMouseButtonDown(0))
    		{
    			Vector2 mousePosition = Input.mousePosition;
    			if (IsTopRightCorner(mousePosition))
    			{
    				HandleTap();
    			}
    		}
    #endif
    	}
    
    	private bool IsTopRightCorner(Vector2 position)
    	{
    		float screenWidth = Screen.width;
    		float screenHeight = Screen.height;
    		float marginX = screenWidth * 0.2f; // 20% chiều rộng
    		float marginY = screenHeight * 0.2f; // 20% chiều cao
    
    		return position.x > screenWidth - marginX && position.y > screenHeight - marginY;
    	}
    
    	private void HandleTap()
    	{
    		float currentTime = Time.time;
    		if (currentTime - lastTapTime > tapThreshold)
    		{
    			tapCount = 0;
    		}
    
    		tapCount++;
    		lastTapTime = currentTime;
    
    		if (tapCount >= 3)
    		{
    			tapCount = 0;
    			onTripleTap?.Invoke();
    		}
    	}
    }
}