using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SakuraSlice.Tests
{
    public sealed class RestaurantPlayTests
    {
        [UnityTest]
        public IEnumerator CafeBootsAndMovesWithRealController()
        {
            RestaurantManager.TestSaveOverride=Path.Combine(Path.GetTempPath(),"sakura-playmode-"+Guid.NewGuid().ToString("N")+".json");
            yield return SceneManager.LoadSceneAsync("Restaurant");
            yield return null;
            RestaurantManager restaurant=UnityEngine.Object.FindFirstObjectByType<RestaurantManager>();
            Assert.IsNotNull(restaurant);
            Assert.IsTrue(restaurant.ViewCamera.orthographic);
            Assert.AreEqual(0,restaurant.Simulation.Economy.Coins);
            Vector3 start=restaurant.Player.transform.position;
            restaurant.Player.SetTestInput(Vector2.right,false);
            yield return new WaitForSeconds(.6f);
            restaurant.Player.SetTestInput(Vector2.zero,false);
            yield return new WaitForSeconds(.25f);
            Assert.Greater(Vector3.Distance(start,restaurant.Player.transform.position),.5f);
            Assert.IsNotNull(restaurant.Player.CollisionBody);
            Assert.GreaterOrEqual(restaurant.CustomerCount,1);
            restaurant.Player.ReleaseTestInput();
            RestaurantManager.TestSaveOverride=null;
        }
    }
}
