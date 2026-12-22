using System;
using UnityEngine;
using System.Collections.Generic;

public class RestaurantTable : MonoBehaviour
{
    [System.Serializable]
    public class Seat
    {
        public Transform seatPose;
        public Transform approachPoint;

        public bool IsReserved { get; internal set; }
        public CustomerAgent Guest { get; internal set; }
    }

    [SerializeField] private Seat[] seats = new Seat[2];
    private static readonly HashSet<RestaurantTable> activeTables = new HashSet<RestaurantTable>();
    public static IReadOnlyCollection<RestaurantTable> ActiveTables => activeTables;
    public static event Action ActiveTablesChanged;


    [Header("Runtime Debug")]
    [SerializeField] private int guestsRemaining;

    public bool isAvailable => AvailableSeats > 0;

    public int AvailableSeats
    {
        get
        {
            int count = 0;
            if (seats == null)
                return 0;
            foreach (Seat seat in seats)
            {
                if (CanReserveSeat(seat))
                    count++;
            }

            return count;
        }
    }

    public int Capacity =>
        seats != null ? seats.Length : 0;

    public Seat GetSeat(int index)
    {
        if (index < 0 || index >= Capacity)
            return null;
        
        return seats[index];
    }
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        activeTables.Clear();
        ActiveTablesChanged = null;
    }

    private void OnEnable()
    {
        if (activeTables.Add(this))
        {
            ActiveTablesChanged?.Invoke();
        }
    }

    private void OnDisable()
    {
        if(activeTables.Remove(this))
            ActiveTablesChanged?.Invoke();
    }

    public bool HasReservations
    {
        get
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (seats[i] != null && seats[i].IsReserved)
                    return true;
            }

            return false;
        }
    }

    private bool CanReserveSeat(Seat seat)
    {
        return seat != null &&
               seat.seatPose != null &&
               seat.approachPoint != null &&
               !seat.IsReserved;
    }

    public int GetSeatNumber(Seat seat)
    {
        return Array.IndexOf(seats, seat) + 1;
    }

    public bool TryReserve(
        int guestCount,
        out Seat[] reservedSeats)
    {
        reservedSeats = null;

        if (!isActiveAndEnabled || guestCount <= 0 ||
            guestCount > AvailableSeats)
            return false;

        Seat[] selectedSeats = new Seat[guestCount];

        int found = 0;

        foreach (Seat seat in seats)
        {
            if (!CanReserveSeat(seat))
                continue;

            selectedSeats[found] = seat;
            found++;

            if (found == guestCount)
                break;
        }

        if (found < guestCount)
            return false;

        foreach (Seat seat in selectedSeats)
        {
            seat.IsReserved = true;
        }

        guestsRemaining += guestCount;

        reservedSeats = selectedSeats;

        return true;
    }

    public bool TryAssignGuest(Seat seat, CustomerAgent guest)
    {
        if (seat == null ||
            guest == null ||
            Array.IndexOf(seats, seat) < 0 ||
            !seat.IsReserved ||
            seat.Guest != null)
            return false;

        seat.Guest = guest;

        return true;
    }

    public void ReleaseSeat(Seat seat, CustomerAgent guest)
    {
        if(seat == null ||
           Array.IndexOf(seats, seat) < 0 ||
           !seat.IsReserved ||
           seat.Guest != guest)
            return;

        seat.Guest = null;
        seat.IsReserved = false;

        guestsRemaining = Mathf.Max(0, guestsRemaining - 1);
    }
}
