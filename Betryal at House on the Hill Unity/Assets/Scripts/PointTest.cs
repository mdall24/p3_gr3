using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PointTest : MonoBehaviour
{
    [SerializeField]
    Camera cam;                // leave empty to use Camera.main
    [SerializeField]
    GameObject objectPrefab;
    [SerializeField]
    MessageReceiver messageReceiver;

    private GameObject truePoint;
    private GameObject ghostCurser;
    private GameObject visibleCurser;
    private bool isVisible;
    private Vector3 mouseWorldPos;
    private Rigidbody2D trueRig;

    void Start()
    {
        visibleCurser = Instantiate(objectPrefab);
        visibleCurser.SetActive(false);
        isVisible = false;
    }

    void Update()
    {
        if (Keyboard.current.oKey.wasPressedThisFrame)
        {
            if (isVisible){
                isVisible = false;
            }
            else {
                isVisible = true;
            }
    
        }

        if (isVisible)
        {
            Vector2 mousePosition = Mouse.current.position.ReadValue();
            bool mouseOnScreen = mousePosition.x >= 0 && mousePosition.x <= Screen.width && mousePosition.y >= 0 && mousePosition.y <= Screen.height;
            visibleCurser.SetActive(mouseOnScreen);

            if (mouseOnScreen)
            {
                mouseWorldPos = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                mouseWorldPos.z = -1f;
                visibleCurser.transform.position = mouseWorldPos;
            }

            if (Keyboard.current.pKey.wasPressedThisFrame){
                Destroy(truePoint);
                // mouseWorldPos = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                // mouseWorldPos.z = -1f;
                truePoint = Instantiate(objectPrefab, mouseWorldPos, Quaternion.identity);

                trueRig = truePoint.GetComponent<Rigidbody2D>();

                Debug.Log($"Manual True position: {trueRig.position}");

                // for (int i = 0; i < 10; i++){
                //     foreach (var rb in messageReceiver.bodies) {
                //     Debug.Log($"balls is stored in the p: {rb.Value.position}");
                //     }
                // }
                StartCoroutine(pointsCoroutine());
            }
        }
    }

        private IEnumerator pointsCoroutine()
    {
        for (int i = 0; i < 10; i++){
            foreach (var rb in messageReceiver.bodies) {
                Debug.Log($"Tracked ingame position: {rb.Value.position}");
                
                yield return new WaitForSeconds(0.1f); //yield on a new YieldInstruction that waits for "x" seconds.
            }
        }
    }
}
