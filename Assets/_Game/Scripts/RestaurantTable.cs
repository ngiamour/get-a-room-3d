using System;
using UnityEngine;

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

    [Header("RuntimeD Debug")]
    [SerializeField] private int guestsRemaining;

    public bool isAvailable => AvailableSeats > 0;

    public int AvailableSeats
    {
        get
        {
            int count = 0;
            foreach (Seat seat in seats)
            {
                if (CanReserveSeat(seat))
                    count++;
            }

            return count;
        }
    }
    public int Capacity => seats.Length;

    public Seat GetSeat(int index)
    {
        return seats[index];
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

        if (guestCount <= 0 ||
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
