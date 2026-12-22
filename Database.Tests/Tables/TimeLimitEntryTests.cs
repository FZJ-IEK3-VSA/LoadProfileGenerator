//-----------------------------------------------------------------------

// <copyright>
//
// Copyright (c) TU Chemnitz, Prof. Technische Thermodynamik
// Written by Noah Pflugradt.
// Redistribution and use in source and binary forms, with or without modification, are permitted provided that the following conditions are met:
//
// Redistributions of source code must retain the above copyright notice, this list of conditions and the following disclaimer.
//  Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following disclaimer
// in the documentation and/or other materials provided with the distribution.
//  All advertising materials mentioning features or use of this software must display the following acknowledgement:
//  “This product includes software developed by the TU Chemnitz, Prof. Technische Thermodynamik and its contributors.”
//  Neither the name of the University nor the names of its contributors may be used to endorse or promote products
//  derived from this software without specific prior written permission.
//
// THIS SOFTWARE IS PROVIDED BY THE UNIVERSITY 'AS IS' AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING,
// BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
// DISCLAIMED. IN NO EVENT SHALL THE UNIVERSITY OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, S
// PECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; L
// OSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT,
// STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF
// ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

// </copyright>

//-----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Automation;
using Common;
using Common.Enums;
using Common.Extensions;
using Common.Tests;
using Database.Helpers;
using Database.Tables.BasicElements;
using Database.Tables.BasicHouseholds;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;


namespace Database.Tests.Tables
{

    public class TimeLimitEntryTests : UnitTestBaseClass
    {
        [Fact]
        [Trait(UnitTestCategories.Category,UnitTestCategories.BasicTest)]
        public void GetOneYearArrayTest()
        {
            using (var db = new DatabaseSetup(Utili.GetCurrentMethodAndClass()))
            {
                db.ClearTable(TimeLimit.TableName);
                db.ClearTable(TimeLimitEntry.TableName);
                var temperaturProfiles = db.LoadTemperatureProfiles();
                var timeLimits = new ObservableCollection<TimeLimit>();
                var dateBasedProfiles = db.LoadDateBasedProfiles();
                TimeLimit.LoadFromDatabase(timeLimits, dateBasedProfiles, db.ConnectionString, false);
                var geographicLocations = db.LoadGeographicLocations(out _,
                    timeLimits, dateBasedProfiles);
                (timeLimits.Count).Should().Be(0);
                var dt = new TimeLimit("hey", db.ConnectionString, Guid.NewGuid().ToStrGuid());
                dt.SaveToDB();

                var dtbe = dt.AddTimeLimitEntry(null, dateBasedProfiles);
                dtbe.AnyAll = AnyAllTimeLimitCondition.Any;
                var dtbe2 = dt.AddTimeLimitEntry(dtbe, dateBasedProfiles);
                dtbe2.RepeaterType = PermissionMode.EveryXDay;
                dtbe2.DailyDayCount = 1;
                dtbe2.StartTimeTimeSpan = new TimeSpan(6, 0, 0);
                dtbe2.EndTimeTimeSpan = new TimeSpan(12, 0, 0);
                var dtbe3 = dt.AddTimeLimitEntry(dtbe, dateBasedProfiles);
                dtbe3.DailyDayCount = 1;
                dtbe3.StartTimeTimeSpan = new TimeSpan(13, 0, 0);
                dtbe3.EndTimeTimeSpan = new TimeSpan(14, 0, 0);

                dtbe.Subentries.Add(dtbe2);
                dtbe.Subentries.Add(dtbe2);
                var r = new Random();
                var vac = new Vacation("vac", null, db.ConnectionString, 1, 99, CreationType.ManuallyCreated, Guid.NewGuid().ToStrGuid());
                vac.SaveToDB();
                vac.AddVacationTime(new DateTime(2014, 3, 1), new DateTime(2014, 5, 1), VacationType.GoAway);
                var timeframes = vac.VacationTimeframes();
                var br = dtbe.GetOneYearArray(new TimeSpan(1, 0, 0), new DateTime(2014, 1, 1), new DateTime(2014, 2, 1),
                    temperaturProfiles[0], geographicLocations[0], r, timeframes, "test", out _, 0, 0, 0, 0);
                for (var i = 0; i < 24; i++)
                {
                    Logger.Info(i + ":" + br[i]);
                }
                db.Cleanup();
            }
        }

        [Fact]
        [Trait(UnitTestCategories.Category,UnitTestCategories.BasicTest)]
        public void TimeLimitEntryTests1()
        {
            using (var db = new DatabaseSetup(Utili.GetCurrentMethodAndClass()))
            {
                db.ClearTable(TimeLimit.TableName);
                db.ClearTable(TimeLimitEntry.TableName);
                var temperaturProfiles = db.LoadTemperatureProfiles();
                var timeLimits = new ObservableCollection<TimeLimit>();
                var dateBasedProfiles = db.LoadDateBasedProfiles();
                TimeLimit.LoadFromDatabase(timeLimits, dateBasedProfiles, db.ConnectionString, false);
                var geographicLocations = db.LoadGeographicLocations(out var holidays,
                    timeLimits, dateBasedProfiles);
                (timeLimits.Count).Should().Be(0);
                var startTime = new DateTime(1900, 1, 1, 6, 0, 0);
                var endTime = new DateTime(1900, 1, 1, 10, 0, 0);
                var dt = new TimeLimitEntry(null, -1, startTime, endTime, PermissionMode.EveryWorkday, 1, 1, true,
                    true, true, true, true, true, true, 1, 1, 1, 1, 1, -100, 100, true, false, null,
                    AnyAllTimeLimitCondition.Any, startTime, endTime, null, 0, 0, false, false, false, false, 5, false,
                    dateBasedProfiles, db.ConnectionString, 0,
                    0, 0, Guid.NewGuid().ToStrGuid());
                var stepsize = new TimeSpan(1, 0, 0);
                var arraystart = new DateTime(2013, 12, 28, 5, 0, 0);
                var arrayend = new DateTime(2014, 1, 3, 9, 0, 0);
                geographicLocations[0].AddHoliday(holidays[0]);
                geographicLocations[0].AddHoliday(holidays[1]);
                geographicLocations[0].Holidays.Count.Should().BeGreaterThan( 1);
                Logger.Info("Holidays:" + geographicLocations[0].Holidays.Count);
                var r = new Random();
                var timeframes = new List<VacationTimeframe>();
                var br = dt.GetOneYearArray(stepsize, arraystart, arrayend, temperaturProfiles[0],
                    geographicLocations[0], r, timeframes, "test", out _, 0, 0, 0, 0);
                var curr = arraystart;
                for (var i = 0; i < br.Length; i++)
                {
                    Logger.Info(curr.ToLongDateString() + " " + curr.ToShortTimeString() + " :" + br[i]);
                    curr = curr.Add(stepsize);
                }

                db.Cleanup();
            }
        }

        [Theory]
        // 121 minutes for the modes that include the end minute, 120 for those that exclude it
        [InlineData(PermissionMode.EveryXDay, 15, 120)]
        [InlineData(PermissionMode.EveryXDay, 1, 120)]
        [InlineData(PermissionMode.EveryXDay, 0, 120)]
        [InlineData(PermissionMode.EveryXMonths, 15, 120)]
        [InlineData(PermissionMode.EveryXWeeks, 15, 121)]
        [InlineData(PermissionMode.EveryWorkday, 15, 121)]
        [InlineData(PermissionMode.Yearly, 15, 121)]
        [Trait(UnitTestCategories.Category, UnitTestCategories.BasicTest)]
        public void RandomizedWindowUsesIndependentStartAndEndOffsetsPerCalendarDay(PermissionMode mode, int amount, int allowedMinutes)
        {
            var entry = TimeLimitEntry.CreateDefaultEntry(-1, null, "", new ObservableCollection<DateBasedProfile>());
            entry.RepeaterType = mode;
            entry.StartWeek = 0;
            entry.StartTimeTimeSpan = TimeSpan.FromHours(6);
            entry.EndTimeTimeSpan = TimeSpan.FromHours(8);
            entry.RandomizeTimeAmount = amount;

            // The second Monday is January 1, the first eligible weekly, monthly and yearly date.
            var start = new DateTime(2023, 12, 25);
            const int days = 8;
            const int minutesPerDay = 24 * 60;
            var random = new BoundsRandom();
            var temperature = new TemperatureProfile("test", null, "", "", Guid.NewGuid().ToStrGuid());
            var location = new GeographicLocation("", null, null, Guid.NewGuid().ToStrGuid());
            var allowed = entry.GetOneYearArray(TimeSpan.FromMinutes(1), start, start.AddDays(days), temperature,
                location, random, new List<VacationTimeframe>(), "test", out _, 0, 0, 0, 0);

            random.OffsetDraws.Should().Be(amount == 0 ? 0 : 2 * days);
            for (var day = 0; day < days; day++) {
                var eligible = mode switch {
                    PermissionMode.EveryXDay => true,
                    PermissionMode.EveryWorkday => day != 5 && day != 6,
                    _ => day == 7
                };
                var startOffset = BoundsRandom.UsesUpperBound(2 * day) ? amount : -amount;
                var endOffset = BoundsRandom.UsesUpperBound(2 * day + 1) ? amount : -amount;
                var firstMinute = day * minutesPerDay + 6 * 60 + startOffset;
                var length = eligible ? allowedMinutes + endOffset - startOffset : 0;
                var actual = Enumerable.Range(day * minutesPerDay, minutesPerDay).Where(i => allowed[i]);
                actual.Should().Equal(Enumerable.Range(firstMinute, length));
            }
        }

        /// <summary>
        /// Returns only the bounds of the requested range. The (start, end) pairs of consecutive days cycle
        /// through all four combinations: both early, both late, shortest window, longest window.
        /// </summary>
        private sealed class BoundsRandom : Random
        {
            private static readonly bool[] UpperBounds = { false, false, true, true, true, false, false, true };

            public int OffsetDraws { get; private set; }

            public override int Next(int minValue, int maxValue)
            {
                return UsesUpperBound(OffsetDraws++) ? maxValue - 1 : minValue;
            }

            public static bool UsesUpperBound(int draw) => UpperBounds[draw % UpperBounds.Length];
        }

        public TimeLimitEntryTests([JetBrains.Annotations.NotNull] ITestOutputHelper testOutputHelper) : base(testOutputHelper)
        {
        }
    }
}