using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerMovementNetwork : NetworkBehaviour
{
    // --- COMPONENTES E REFERÊNCIAS ---
    [Header("Referências")]
    [SerializeField] private float velocidadeAndar = 5f;
    [SerializeField] private float velocidadeCorrer = 8f;
    [SerializeField] private float forcaPulo = 10f;
    [SerializeField] private GameObject magiaPreFab;
    [SerializeField] private GameObject quebraPreFab;
    [SerializeField] private Transform miraMagia;
    [SerializeField] private int forcaArremeco = 20;
    [SerializeField] private Transform bodyTransform;

    private Rigidbody rb;
    private Animator animator;
    private SistemaDeVidaRede sVida;

    // --- ESTADO LOCAL DO JOGADOR ---
    private float velocidadeAtual;
    private bool estaNoChao = true;
    private bool parado = false;

    // --- ESTADO SINCRONIZADO EM REDE ---
    private NetworkVariable<bool> networkTemChave = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private NetworkVariable<int> networkNumeroChave = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // --- SINGLETON LOCAL ---
    public static PlayerMovementNetwork LocalInstance { get; private set; }

    #region Ciclo de Vida (Network e Unity)

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            LocalInstance = this;
            if (bodyTransform != null)
            {
                bodyTransform.gameObject.SetActive(false);
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            LocalInstance = null;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        sVida = GetComponent<SistemaDeVidaRede>();
    }

    private void Start()
    {
        velocidadeAtual = velocidadeAndar;
    }

    #endregion

    #region Input e Updates

    private void Update()
    {
        if (!IsOwner) return;

        if (!sVida.EstaVivo.Value)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space) && estaNoChao)
        {
            Pular();
        }

        if (Input.GetMouseButtonDown(1))
        {
            LancarMagiaServerRpc();
        }

        if (Input.GetMouseButtonDown(0))
        {
            AtacarServerRpc();
        }
    }

    private void FixedUpdate()
    {
        if (!IsOwner) return;

        if (sVida.EstaVivo.Value && !parado)
        {
            Movimentar();
        }
    }

    #endregion

    #region Lógica de Movimento (Executada pelo Cliente)

    private void Movimentar()
    {
        float inputH = Input.GetAxis("Horizontal");
        Vector3 moveDirection = new Vector3(inputH, 0, 0);

        if (Input.GetKey(KeyCode.LeftShift))
        {
            velocidadeAtual = velocidadeCorrer;
            animator.SetBool("Correr", true); // REMOVIDO: 'if (IsOwner)' é redundante aqui
        }
        else
        {
            velocidadeAtual = velocidadeAndar;
            animator.SetBool("Correr", false); // REMOVIDO: 'if (IsOwner)' é redundante aqui
        }

        if (moveDirection != Vector3.zero)
        {
            Vector3 moveForward = rb.position + moveDirection * velocidadeAtual * Time.fixedDeltaTime;
            rb.MovePosition(moveForward);

            transform.rotation = Quaternion.LookRotation(moveDirection);
            animator.SetBool("Andar", true); // REMOVIDO: 'if (IsOwner)' é redundante aqui
        }
        else
        {
            animator.SetBool("Andar", false); // REMOVIDO: 'if (IsOwner)' é redundante aqui
        }
    }

    private void Pular()
    {
        rb.AddForce(Vector3.up * forcaPulo, ForceMode.Impulse);
        animator.SetTrigger("Pular"); // REMOVIDO: 'if (IsOwner)' é redundante aqui
    }

    #endregion

    #region Ações em Rede (Cliente pede, Servidor executa)

    [ServerRpc]
    private void LancarMagiaServerRpc()
    {
        if (sVida.ManaAtual.Value > 0)
        {
            sVida.UsarMana(10);

            GameObject magia = Instantiate(magiaPreFab, miraMagia.position, miraMagia.rotation);
            magia.GetComponent<NetworkObject>().Spawn(true);

            Rigidbody rbMagia = magia.GetComponent<Rigidbody>(); // CORRIGIDO: Usando GetComponent em vez de Get...InChildren
            rbMagia.AddForce(miraMagia.forward * forcaArremeco, ForceMode.Impulse);

            // CORRIGIDO: A animação PRECISA de ser acionada no servidor para que TODOS a vejam.
            // A verificação 'if (IsOwner)' aqui seria sempre falsa e impedia a animação de disparar.
            animator.SetTrigger("Magia");
        }
    }

    [ServerRpc]
    private void AtacarServerRpc()
    {
        GameObject quebraFx = Instantiate(quebraPreFab, miraMagia.position, miraMagia.rotation);
        quebraFx.GetComponent<NetworkObject>().Spawn(true);

        // CORRIGIDO: Mesma lógica da magia. A animação de ataque é acionada no servidor.
        animator.SetTrigger("Atacar");
    }

    [ServerRpc]
    private void InteragirServerRpc(NetworkObjectReference targetRef)
    {
        if (targetRef.TryGet(out NetworkObject targetObject))
        {
            if (targetObject.CompareTag("Mana"))
            {
                sVida.CargaMana(50);
                targetObject.Despawn();
            }
            else if (targetObject.CompareTag("Vida"))
            {
                sVida.CargaVida(50);
                targetObject.Despawn();
            }
            else if (targetObject.CompareTag("Chave"))
            {
                networkTemChave.Value = true;
                networkNumeroChave.Value = targetObject.GetComponent<Chave>().NumeroPorta();
                targetObject.Despawn();
            }
        }
    }

    #endregion

    #region Colisões e Gatilhos (Triggers)

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Floor"))
        {
            estaNoChao = true;
            animator.SetBool("EstaNoChao", true); // REMOVIDO: 'if (IsOwner)' é redundante aqui
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Floor"))
        {
            estaNoChao = false;
            animator.SetBool("EstaNoChao", false); // REMOVIDO: 'if (IsOwner)' é redundante aqui
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!IsOwner) return;

        if (Input.GetKey(KeyCode.E))
        {
            if (other.TryGetComponent<NetworkObject>(out var networkObject))
            {
                InteragirServerRpc(networkObject);
            }
        }
    }

    #endregion
}