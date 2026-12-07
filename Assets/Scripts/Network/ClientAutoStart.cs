using UnityEngine;
using TMPro;

public class ClientAutoStart : MonoBehaviour
{
    [SerializeField] private TMP_InputField joinCodeInput;

    public void JoinSession()
    {
        if (joinCodeInput == null)
        {
            Debug.LogError("CLIENT: joinCodeInput is not assigned in Inspector!");
            return;
        }

        if (UnityServicesManager.Instance != null)
        {
            UnityServicesManager.Instance.JoinClientSession(joinCodeInput.text);
        }
        else
        {
            Debug.LogError("UnityServicesManager is missing from Scene 0 (Start-Menu)!");
        }
    }
}