using Unity.Netcode;
using UnityEngine;

public class HospedarServidor : MonoBehaviour
{
    public void IniciarServidor()
    {
        NetworkManager.Singleton.StartHost();
    }
}
