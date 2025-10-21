using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;

public class CinemachineTargetController : MonoBehaviour
{
    private CinemachineCamera virtualCamera;

    private void Awake()
    {
        // Obtém a referência da câmara virtual que está neste mesmo GameObject
        virtualCamera = GetComponent<CinemachineCamera>();
    }

    private void Update()
    {
        // Se a câmara ainda não tem um alvo para seguir E o jogador local já existe...
        if (virtualCamera.Follow == null && PlayerMovementNetwork.LocalInstance != null)
        {
            // ...atribui o transform do jogador local aos campos Follow e LookAt.
            Transform targetTransform = PlayerMovementNetwork.LocalInstance.transform;

            Debug.Log($"Câmara Cinemachine encontrou o alvo: {targetTransform.name}");

            virtualCamera.Follow = targetTransform;
            virtualCamera.LookAt = targetTransform;
        }
    }
}