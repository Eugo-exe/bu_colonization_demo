using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

public class CargoSlot : MonoBehaviour, IDropHandler
{
    [SerializeField]
    private NavalUnit ship;

    [SerializeField]
    private int holdId;

    [SerializeField]
    private CargoDrag cargoDrag;
    public CargoDrag CargoDrag { get { return cargoDrag; } set { cargoDrag = value; } }

    [SerializeField]
    private UIManager uiMgr;

    [SerializeField]
    private GameManager gameMgr;

    [SerializeField]
    private EuropeManager EUMgr;

    void Awake()
    {
        uiMgr = UIManager.instance;
        gameMgr = GameManager.instance;
        EUMgr = EuropeManager.instance;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SlotInit(NavalUnit ship, int holdId)
    {
        this.ship = ship;
        this.holdId = holdId;
    }

    public void OnDrop(PointerEventData eventData)
    {
        //Debug.Log($"Drop on Slot:{holdId}");

        if (ship == null || eventData.pointerDrag == null) return;
        if (ship.CargoList.Count > holdId)//there's something in this hold
        {
            if (ship.CargoList[holdId].Quantity >= 100)
                return;
        }
        GameObject obj = eventData.pointerDrag;
        StockDrag stockDrag = obj.GetComponent<StockDrag>();

        if (stockDrag == null)
            return;

        /*cargoDrag.IconParent = transform;
        cargoObj.transform.position = transform.position;*/

        int requested = stockDrag.Cargo.Quantity;
        if (uiMgr.InEurope)
        {
            int price = EUMgr.EuropeStocks[stockDrag.Cargo.ProductID].AskPrice;
            if (price <= 0) return;
            requested = Mathf.Min(requested, gameMgr.PlayerFaction.Money / price);
        }
        if (requested <= 0) return;
        int rejected = ship.AddCargo(holdId, new Cargo(stockDrag.Cargo.ProductID, requested));
        int accepted = requested - rejected;
        if (accepted <= 0) return;
        int cargoLeft = stockDrag.Cargo.Quantity - accepted;
        
        if (uiMgr.InEurope)
        {
            uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlotsEurope);
            //Buy from market
            gameMgr.PlayerFaction.Money -=
                accepted * EUMgr.EuropeStocks[stockDrag.Cargo.ProductID].AskPrice;

            uiMgr.UpdateMoneyEuropeText();

            EUMgr.UpdateEuropePrice(stockDrag.Cargo.ProductID);
        }
        else
            uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlots);

        stockDrag.Cargo.Quantity = cargoLeft;
    }
}
