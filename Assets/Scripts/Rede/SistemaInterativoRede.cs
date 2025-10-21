using System.Collections;
using TMPro;
using Unity.Netcode; // 1. Adicionar namespace do Netcode
using UnityEngine;
using UnityEngine.UI;

public class SistemaInterativoRede : NetworkBehaviour // 2. Herdar de NetworkBehaviour
{
    [Header("Referências da Interface (Arrastar da Hierarquia)")]
    [SerializeField] private Image spriteInterface;
    [SerializeField] private TextMeshProUGUI textoAviso;

    [Header("Configurações")]
    [SerializeField] private float tempoExibir;

    // O método Start é chamado apenas uma vez
    private void Start()
    {
        // Garante que as referências não são nulas. Se forem, avisa no console.
        if (spriteInterface == null || textoAviso == null)
        {
            Debug.LogError("Referências da UI não atribuídas no Inspector do SistemaInterativo!");
            return;
        }

        // Desativa a UI no início
        spriteInterface.enabled = false;
        textoAviso.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        // 3. GUARDA DE PROPRIEDADE: Apenas o dono deste objeto pode processar triggers de UI.
        if (!IsOwner) return;

        if (other.gameObject.TryGetComponent<Avisos>(out Avisos a))
        {
            StartCoroutine(ExibirAviso(a.SpriteAviso(), a.AvisoTexto(), a.CorAviso()));

            if (a.AvisoTemporario())
            {
                // Em vez de destruir localmente, pedimos ao servidor para destruir o objeto para todos.
                if (other.TryGetComponent<NetworkObject>(out var netObj))
                {
                    StartCoroutine(TimerAvisoTemporario(netObj));
                }
            }
        }
    }

    IEnumerator TimerAvisoTemporario(NetworkObject g)
    {
        yield return new WaitForSeconds(tempoExibir);
        // Pede ao servidor para destruir o objeto
        RequestDestroyObjectServerRpc(g);
    }

    // 4. RPC para o servidor destruir um objeto
    [ServerRpc(RequireOwnership = false)] // Ownership não é necessária, pois o servidor faz a ação
    private void RequestDestroyObjectServerRpc(NetworkObjectReference objRef)
    {
        if (objRef.TryGet(out NetworkObject netObj))
        {
            if (netObj != null && netObj.IsSpawned)
            {
                netObj.Despawn();
            }
        }
    }

    IEnumerator ExibirAviso(Sprite s, string t, Color c)
    {
        // Ativando os objetos
        spriteInterface.enabled = true;
        textoAviso.enabled = true;

        // Passando a sprite e definindo a cor do ícone
        spriteInterface.sprite = s;
        spriteInterface.color = c;

        // Passando a sprite e definindo a cor do texto
        textoAviso.text = t;
        textoAviso.color = c;

        // Exibe o aviso por x segundos
        yield return new WaitForSeconds(tempoExibir);

        // Desativando os objetos
        spriteInterface.enabled = false;
        textoAviso.enabled = false;
    }
}