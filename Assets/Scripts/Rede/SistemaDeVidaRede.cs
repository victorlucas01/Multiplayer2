using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class SistemaDeVidaRede : NetworkBehaviour
{
    [Header("Configurações Iniciais")]
    [SerializeField] private int vidaMaxima = 100;
    [SerializeField] private int manaMaxima = 100;

    [Header("Referências da UI (Arrastar da Cena)")]
    [SerializeField] private Slider manaIndicador;
    [SerializeField] private Slider vidaIndicador;

    // --- ESTADO SINCRONIZADO EM REDE ---
    // Apenas o servidor pode alterar estes valores. A mudança é replicada para todos os clientes.
    public NetworkVariable<int> VidaAtual = new NetworkVariable<int>();
    public NetworkVariable<int> ManaAtual = new NetworkVariable<int>();
    public NetworkVariable<bool> EstaVivo = new NetworkVariable<bool>();

    // --- Variáveis Locais ---
    private Animator animator;
    private bool podeRecarregarMana = true;

    #region Setup e Sincronização

    public override void OnNetworkSpawn()
    {
        animator = GetComponent<Animator>();

        // O servidor é responsável por inicializar os valores
        if (IsServer)
        {
            VidaAtual.Value = vidaMaxima;
            ManaAtual.Value = manaMaxima;
            EstaVivo.Value = true;
        }

        // Todos os clientes (incluindo o servidor/host) subscrevem-se aos eventos de mudança
        VidaAtual.OnValueChanged += OnVidaChanged;
        ManaAtual.OnValueChanged += OnManaChanged;

        // Atualiza a UI inicial para todos os clientes
        OnVidaChanged(0, VidaAtual.Value);
        OnManaChanged(0, ManaAtual.Value);
    }

    public override void OnNetworkDespawn()
    {
        // Limpeza dos eventos quando o objeto é destruído
        VidaAtual.OnValueChanged -= OnVidaChanged;
        ManaAtual.OnValueChanged -= OnManaChanged;
    }

    // Este método é chamado em TODOS os clientes quando a vida muda no servidor
    private void OnVidaChanged(int valorAnterior, int novoValor)
    {
        // Apenas o cliente que é dono deste objeto deve atualizar a SUA própria barra de vida
        if (IsOwner)
        {
            if (vidaIndicador != null)
                vidaIndicador.value = novoValor;
        }
    }

    // Este método é chamado em TODOS os clientes quando a mana muda no servidor
    private void OnManaChanged(int valorAnterior, int novoValor)
    {
        if (IsOwner)
        {
            if (manaIndicador != null)
                manaIndicador.value = novoValor;
        }
    }

    #endregion

    #region Lógica Autoritativa do Servidor

    // --- MÉTODOS PÚBLICOS (Chamados por outros scripts, como o da Magia) ---

    public void TomarDano(int dano)
    {
        // GUARDA DE AUTORIDADE: Apenas o servidor pode executar esta lógica
        if (!IsServer || !EstaVivo.Value) return;

        VidaAtual.Value -= dano;

        if (VidaAtual.Value <= 0)
        {
            VidaAtual.Value = 0;
            EstaVivo.Value = false;
            MorrerClientRpc();
        }
        else
        {
            TocarAnimacaoHitClientRpc();
        }
    }

    public void CargaVida(int carga)
    {
        if (!IsServer) return;
        VidaAtual.Value = Mathf.Min(VidaAtual.Value + carga, vidaMaxima);
    }

    public void CargaMana(int carga)
    {
        if (!IsServer) return;
        ManaAtual.Value = Mathf.Min(ManaAtual.Value + carga, manaMaxima);
    }

    public void UsarMana(int custo)
    {
        if (!IsServer) return;
        if (ManaAtual.Value >= custo)
        {
            ManaAtual.Value -= custo;
            // A lógica de recarga de mana também deve ser controlada pelo servidor
            if (podeRecarregarMana)
            {
                StartCoroutine(RecarregaMana());
            }
        }
    }

    private System.Collections.IEnumerator RecarregaMana()
    {
        podeRecarregarMana = false;
        yield return new WaitForSeconds(2f); // Um delay antes de começar a recarregar

        while (ManaAtual.Value < manaMaxima)
        {
            ManaAtual.Value += 5;
            yield return new WaitForSeconds(0.5f);
        }
        ManaAtual.Value = manaMaxima;
        podeRecarregarMana = true;
    }

    #endregion

    #region Efeitos Visuais (Client RPCs)

    [ClientRpc]
    private void MorrerClientRpc()
    {
        if (animator != null) animator.SetTrigger("Morrer");

        if (IsOwner)
        {
            // Desativa o controlo e outros componentes para o jogador local
            GetComponent<PlayerMovementNetwork>().enabled = false;
            // Adicione aqui outros componentes a desativar se necessário
        }
    }

    [ClientRpc]
    private void TocarAnimacaoHitClientRpc()
    {
        if (animator != null) animator.SetTrigger("Hit");
    }

    #endregion
}