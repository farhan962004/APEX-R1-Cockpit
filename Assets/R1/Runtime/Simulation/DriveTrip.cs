using System;

namespace Apex.R1
{
    // One ignition cycle. Distance can include operator-staged route jumps. Speed and time
    // use only timed vehicle samples; a lost sensor never silently becomes stationary time.
    internal struct DriveReadings
    {
        internal double Distance, SampledDistance, StagedDistance, OdometerKm;
        internal double MovingSeconds, StoppedSeconds, UnknownSeconds, PeakKph;
        internal bool Private;
        internal long EndedUtc;
        internal GroundsStop LastArrival;
        internal double ObservedSeconds => MovingSeconds + StoppedSeconds;
        internal double ElapsedSeconds => ObservedSeconds + UnknownSeconds;
        internal bool HasSpeed => MovingSeconds > 0 && SampledDistance > 0;
        internal double? AverageKph => HasSpeed ? 3.6 * SampledDistance / ObservedSeconds : (double?)null;
        internal static long WholeSeconds(double seconds) => (long)Math.Floor(Math.Max(0, seconds) + .000001);

        // Keep the whole-second breakdown equal to the elapsed clock. Largest remainders
        // receive the spare seconds. Rates continue to use the original subsecond samples.
        internal (long Moving, long Stopped, long Unavailable) DisplaySeconds
        {
            get
            {
                long moving = (long)Math.Floor(MovingSeconds), stopped = (long)Math.Floor(StoppedSeconds), lost = (long)Math.Floor(UnknownSeconds);
                double movingRemainder = MovingSeconds - moving, stoppedRemainder = StoppedSeconds - stopped, lostRemainder = UnknownSeconds - lost;
                long remaining = WholeSeconds(ElapsedSeconds) - moving - stopped - lost;
                const double tie = .000001;
                while (remaining-- > 0)
                {
                    if (movingRemainder >= stoppedRemainder - tie && movingRemainder >= lostRemainder - tie)
                    {
                        moving++; movingRemainder = -1;
                    }
                    else if (stoppedRemainder >= lostRemainder - tie)
                    {
                        stopped++; stoppedRemainder = -1;
                    }
                    else { lost++; lostRemainder = -1; }
                }
                return (moving, stopped, lost);
            }
        }

        internal void Sample(double seconds, double beforeKph, double afterKph, double metres)
        {
            double moving = metres > 0 ? seconds : 0;
            if (moving > 0 && afterKph == 0 && beforeKph > 0)
                moving = Math.Min(seconds, 7.2 * metres / beforeKph);
            MovingSeconds += moving;
            StoppedSeconds += seconds - moving;
            SampledDistance += metres;
            if (moving > 0) PeakKph = Math.Max(PeakKph, Math.Max(beforeKph, afterKph));
        }
    }

    public sealed partial class CockpitState
    {
        DriveReadings trip;
        DriveReadings? previousTrip;
        double sampledSinceAdvance;
        internal DriveReadings CurrentTrip
        {
            get { var reading = trip; reading.OdometerKm = odometer; return reading; }
        }
        internal DriveReadings? PreviousTrip => Flag("guest") || Flag("valet") ? null : previousTrip;
        public double TripMetres => trip.Distance;
        internal double? PreviousDriveMetres => PreviousTrip?.Distance;

        void CloseDrive()
        {
            if (trip.Distance > 0 && !trip.Private && !Flag("guest") && !Flag("valet"))
            {
                trip.EndedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                previousTrip = CurrentTrip;
                OwnerDriveClosed?.Invoke();
            }
            startNewTripOnIgnition = true;
            sampledSinceAdvance = 0;
        }

        void SampleTripPhysics(double seconds, double beforeKph, double afterKph, double metres)
        {
            trip.Sample(seconds, beforeKph, afterKph, metres);
            sampledSinceAdvance += seconds;
        }

        void AdvanceTripClock(double seconds)
        {
            double unsampled = Math.Max(0, seconds - sampledSinceAdvance);
            sampledSinceAdvance = 0;
            if (!Flag("engine") || unsampled < .000001) return;
            if (!Flag("core"))
            {
                trip.UnknownSeconds += unsampled;
                return;
            }
            // Drive and Reverse own their fixed physics clocks. The display clock also ticks in Park.
            if (LiveDrive || ParkingActive) return;
            if (!double.TryParse(Get("speed"), System.Globalization.NumberStyles.Float, Invariant, out double speed) ||
                !(speed >= 0 && speed <= V8Longitudinal.TopSpeedKph) || Flag("moving") != (speed > 0))
            {
                trip.UnknownSeconds += unsampled;
                return;
            }
            double metres = Flag("moving") ? speed * unsampled / 3.6 : 0;
            RecordTravel(metres);
            trip.Sample(unsampled, speed, speed, metres);
        }

        internal string TripSpeed(double? kph)
        {
            if (!kph.HasValue) return "—";
            bool miles = Get("distanceUnit") == "Miles";
            return (miles ? kph.Value / 1.609344 : kph.Value).ToString("0", Invariant) + (miles ? " mph" : " km/h");
        }

        internal static string TripDuration(double seconds)
        {
            long total = DriveReadings.WholeSeconds(seconds);
            return total >= 3600 ? (total / 3600).ToString(Invariant) + ":" + (total / 60 % 60).ToString("00", Invariant) + ":" + (total % 60).ToString("00", Invariant) :
                (total / 60).ToString(Invariant) + ":" + (total % 60).ToString("00", Invariant);
        }

        internal string TripDistanceText(double metres)
        {
            bool miles = Get("distanceUnit") == "Miles";
            if (metres >= (miles ? 160.9344 : 1000)) return RouteDistance(metres);
            return (miles ? metres / .3048 : metres).ToString("0", Invariant) + (miles ? " ft" : " m");
        }

        internal string TripOdometerText(double kilometres)
        {
            bool miles = Get("distanceUnit") == "Miles";
            return Math.Floor(miles ? kilometres / 1.609344 : kilometres).ToString("N0", Invariant) + (miles ? " mi" : " km");
        }
    }
}
