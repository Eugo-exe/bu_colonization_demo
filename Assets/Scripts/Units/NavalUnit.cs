using System.Collections.Generic;
using UnityEngine;

public enum NavalUnitType
{
    Caravel,
    Merchantman,
    Galleon,
    Privateer,
    Frigate,
    ManOWar
}

public class NavalUnit : Unit
{
    [SerializeField]
    private NavalUnitType navalUnitType;
    public NavalUnitType NavalUnitType { get { return navalUnitType; } set { navalUnitType = value; } }

    [SerializeField]
    private bool armed = false;

    [SerializeField]
    private int cargoHoldNum;
    public int CargoHoldNum { get { return cargoHoldNum; } }

    [SerializeField]
    private List<LandUnit> passengers = new List<LandUnit>();
    public List<LandUnit> Passengers { get { return passengers; } set { passengers = value; } }

    [SerializeField]
    private GameObject passengerParent;
    public GameObject PassengerParent { get { return passengerParent; } }

    [SerializeField]
    private List<Cargo> cargoList = new List<Cargo>();
    public List<Cargo> CargoList { get { return cargoList; } set { cargoList = value; } }

    public void UnitInit(GameManager gameMgr, Faction fact, NavalUnitData data)
    {
        base.gameMgr = gameMgr;
        faction = fact;
        flagSprite.sprite = fact.ShieldIcon;

        unitName = data.unitName;
        movePointMax = data.movePointMax;
        movePoint = data.movePointMax;
        strength = data.strength;
        visualRange = data.visualRange;
        unitSprite.sprite = data.shipIcon;
        RefreshPointerCollider();

        navalUnitType = data.navalUnitType;
        armed = data.armed;
        cargoHoldNum = data.cargoHoldNum;
    }

    public override bool CanMoveToHex(Hex target)
    {
        return base.CanMoveToHex(target) && (target.HexType == HexType.Ocean
            || (target.HasTown && target.Town != null && target.Town.Faction == faction));
    }

    public override void StayOnHex(Hex hex)
    {
        base.StayOnHex(hex);

        foreach (LandUnit passenger in passengers)
        {
            //Remove passenger from old ocean hex
            if (passenger.CurHex != null) passenger.CurHex.UnitsInHex.Remove(passenger);
            //Add passenger to new ocean hex
            if (!hex.UnitsInHex.Contains(passenger)) hex.UnitsInHex.Add(passenger);

            passenger.CurHex = hex;
            passenger.CurPos = hex.Pos;
        }

        gameMgr.CheckUnmetFaction(this);

        gameMgr.CheckShipToEurope();

        if (faction == gameMgr.PlayerFaction)
            gameMgr.CheckIfFoundNewLand(hex);

        if (destinationHex != null)
            CheckMoveToDestination();
    }

    public int AddCargo(int id, Cargo newCargo)
    {
        if (newCargo == null || newCargo.Quantity <= 0 || id < 0) return newCargo?.Quantity ?? 0;
        int capacity;
        if (id < cargoList.Count)
        {
            if (cargoList[id].ProductID != newCargo.ProductID) return newCargo.Quantity;
            capacity = Mathf.Max(0, 100 - cargoList[id].Quantity);
        }
        else
        {
            if (cargoList.Count + passengers.Count >= cargoHoldNum) return newCargo.Quantity;
            capacity = 100;
        }
        int accepted = Mathf.Min(capacity, newCargo.Quantity);
        if (accepted == 0) return newCargo.Quantity;
        if (id < cargoList.Count) cargoList[id].Quantity += accepted;
        else cargoList.Add(new Cargo(newCargo.ProductID, accepted));
        // Leave the caller's quantity untouched so it can account for accepted goods exactly once.
        return newCargo.Quantity - accepted;
    }
}
