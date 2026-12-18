using System;
using UnityEngine;

public class RestaurantTable : MonoBehaviour
{
    [System.Serializable]
    public class Seat
    {
        public Transform seatPose;
        public Transform approachPoint;
    }

    [SerializeField] private Seat[] seats = new Seat[2];

    [Header("RuntimeD Debug")]
    [SerializeField] private int guestsRemaining;

    public bool isAvailable => guestsRemaining == 0;
    public int Capacity => seats.Length;

    public Seat GetSeat(int index)
    {
        return seats[index];
    }

    public bool TryReserve(int guestCount)
    {
        if (!isAvailable || guestCount <= 0 || guestCount > Capacity)
            return false;

        for (int i = 0; i < guestCount; i++)
        {
            Seat seat = seats[i];

            if (seat == null || seat.seatPose == null || seat.approachPoint == null)
                return false;
        }

        guestsRemaining = guestCount;
        return true;
    }

    public void GuestsLeft()
    {
        guestsRemaining = Mathf.Max(0, guestsRemaining - 1);
    }
}
