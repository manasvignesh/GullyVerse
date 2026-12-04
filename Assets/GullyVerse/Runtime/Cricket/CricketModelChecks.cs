using System;
using System.Collections.Generic;
using UnityEngine;

namespace GullyVerse.Cricket
{
    internal static class CricketModelChecks
    {
        public static void Run(List<string> report)
        {
            var match = new StreetMatch();
            Require(match.Balls == 0 && match.Innings == 0 && match.Target == 0,"Fresh match",report);
            int delivery = match.BeginDelivery();
            Require(match.BeginDelivery() == 0 && !match.Resolve(delivery+1,DeliveryOutcome.Six),
                "Open delivery prevents duplicate delivery and stale event scoring",report);
            Require(match.Resolve(delivery,DeliveryOutcome.Four) && !match.Resolve(delivery,DeliveryOutcome.Six)
                && match.Runs == 4 && match.Balls == 1,"Four scores once and costs one legal ball",report);
            for(int i=0;i<5;i++)
                match.Resolve(match.BeginDelivery(),DeliveryOutcome.Dot);
            Require(match.Innings == 1 && match.Target == 5 && match.Balls == 0,"Six legal deliveries end the over and set target",report);
            match.Resolve(match.BeginDelivery(),DeliveryOutcome.Six);
            Require(match.Result == MatchResult.Lost && match.Runs == 6 && match.BeginDelivery() == 0,
                "Chase ends immediately when target is reached",report);
            match = new StreetMatch(2,2);
            match.Resolve(match.BeginDelivery(),DeliveryOutcome.Bowled);
            match.Resolve(match.BeginDelivery(),DeliveryOutcome.Caught);
            Require(match.Innings == 1 && match.FirstWickets == 2 && match.Target == 1,"Wicket limit ends inning",report);
            match.Resolve(match.BeginDelivery(),DeliveryOutcome.Bowled);
            match.Resolve(match.BeginDelivery(),DeliveryOutcome.Caught);
            Require(match.Result == MatchResult.Tied,"Equal scores after final wicket tie the match",report);

            var ball = new TennisBall();
            ball.Release(CricketAthlete.BowlHand(CricketAthlete.ReleaseAge),
                StreetPitch.DeliveryVelocity(CricketAthlete.BowlHand(CricketAthlete.ReleaseAge),0,.54f));
            var bounce = false;
            float firstBounceX = 0;
            for(int i=0;i<300;i++)
            {
                if (ball.Step(TennisBall.StepSize,default) == BallEvent.Bounce && !bounce)
                {
                    bounce = ball.Velocity.y > 0f;
                    firstBounceX = ball.Position.x;
                }
            }
            Require(bounce && firstBounceX > 28 && firstBounceX < 34,$"Regulation delivery bounces once into the hitting lane, first at x={firstBounceX:F2}",report);
            ball.Release(new Vector3(37.60f,.25f,3.05f),new Vector3(180f,0,0));
            Require(ball.Step(TennisBall.StepSize,default) == BallEvent.Wicket && ball.Velocity.x < 0,
                "Swept wicket intercepts a fast ball crossing the whole wicket thickness in one tick",report);
            Require(ball.Step(TennisBall.StepSize,default) != BallEvent.Wicket,"Wicket emits once",report);

            var perfect = new BatSwing(.175f,.62f,.94f);
            var mistimed = new BatSwing(.105f,.62f,.94f);
            Require(perfect.ExitVelocity(Vector3.right*16,.54f).magnitude > mistimed.ExitVelocity(Vector3.right*16,.54f).magnitude,
                "Timing changes strike pace and elevation",report);
            Require(perfect.ExitVelocity(Vector3.right*16,.54f).z > 0 && new BatSwing(.175f,-.62f,.94f).ExitVelocity(Vector3.right*16,.54f).z < 0,
                "Shot direction changes physical exit heading",report);
            perfect.Pose(out Vector3 grip,out Vector3 tip);
            Vector3 middle = Vector3.Lerp(grip,tip,.48f);
            ball.Release(middle-Vector3.right*.25f,new Vector3(125f,0,0));
            Require(ball.Step(TennisBall.StepSize,perfect) == BallEvent.Bat && ball.Velocity.x < 0,
                "Swept blade intercepts a fast delivery and changes its physical velocity",report);
            BallEvent boundary = BallEvent.None;
            int boundaryEvents = 0;
            bool wall = false;
            for(int i=0;i<600;i++)
            {
                var result = ball.Step(TennisBall.StepSize,perfect);
                if (result == BallEvent.Four || result == BallEvent.Six)
                {
                    boundaryEvents++;
                    boundary = result;
                }
                wall |= result == BallEvent.Wall;
            }
            Require(boundary == BallEvent.Six && boundaryEvents == 1 && wall,"Aerial boundary scores six once and containment walls deflect it",report);
            ball.Release(new Vector3(18f,.114f,3.1f),new Vector3(-4,-.3f,0));
            for(int i=0;i<700;i++)
                ball.Step(TennisBall.StepSize,default);
            Require(ball.Velocity.sqrMagnitude < .001f && ball.Position.x >= 13.55f,
                "Low rolling ball stops inside the environment",report);
        }

        internal static void Require(bool condition,string description,List<string> report)
        {
            report.Add($"{(condition ? "PASS" : "FAIL")}  {description}");
            if (!condition)
                throw new InvalidOperationException(description);
        }
    }
}
