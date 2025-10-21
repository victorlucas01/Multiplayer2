using UnityEngine;
using Unity.Netcode; // É crucial adicionar este namespace

// O script precisa de herdar de NetworkBehaviour para ter acesso às funções de rede
public class MagiaRede : NetworkBehaviour
{
    [SerializeField] private int danoMagia;
    [SerializeField] private GameObject destroyMagiaPreFab; // Este prefab também precisa de ser um objeto de rede

    // OnCollisionEnter é chamado em todos os clientes e no servidor
    private void OnCollisionEnter(Collision collision)
    {
        // --- GUARDA DE AUTORIDADE ---
        // Apenas o servidor deve processar a lógica de colisão.
        // Se este código não for executado no servidor, ele para aqui.
        if (!IsServer) return;

        // A lógica abaixo agora só é executada no servidor

        // 1. Lógica de Dano/Interação
        if (collision.gameObject.CompareTag("Quebra"))
        {
            var objetoQuebra = collision.gameObject.GetComponent<ObjetoQuebra>();
            if (objetoQuebra != null)
            {
                // O servidor diz ao objeto para quebrar.
                // O script ObjetoQuebra também precisa de sincronizar o seu estado (ex: vida)
                objetoQuebra.Quebrar(danoMagia);
            }
        }

        // 2. Instanciar o Efeito de Destruição na Rede
        if (destroyMagiaPreFab != null)
        {
            // O servidor instancia o efeito...
            GameObject destroyEffect = Instantiate(destroyMagiaPreFab, transform.position, transform.rotation);
            // ...e o "spawna" para que todos os clientes o vejam.
            destroyEffect.GetComponent<NetworkObject>().Spawn(true);
        }

        // 3. Destruir o Projétil na Rede
        // Em vez de Destroy(), usamos Despawn() para remover o objeto de todos os clientes.
        GetComponent<NetworkObject>().Despawn();
    }
}
