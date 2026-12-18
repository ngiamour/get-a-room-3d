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

    public Seat GetSeat(int index)
    {
        return seats[index];
    }

    public bool TryReserve()
    {
        if (!isAvailable || seats.Length != 2)
            return false;

        foreach (Seat seat in seats)
        {
            if (seat == null || seat.seatPose == null || seat.approachPoint == null)
                return false;
        }

        guestsRemaining = 2;
        return true;
    }

    public void GuestsLeft()
    {
        guestsRemaining = Mathf.Max(0, guestsRemaining - 1);
    }
}
