using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using AnchorChain;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using MapControl;
using Noesis;
using SeaPower;
using SeapowerUI;
using SeapowerUI.ViewModels;
using UniRx;
using UnityEngine;

namespace CarrierMishaps;

[ACPlugin("com.silvio.seapower.carriermishaps", "Carrier Mishaps", "0.2.0", null, null)]
public class AnchorChainEntry : IAnchorChainMod
{
	public void TriggerEntryPoint()
	{
		Assembly self = typeof(Plugin).Assembly;
		AppDomain.CurrentDomain.AssemblyResolve += (object s, ResolveEventArgs a) => (!(new AssemblyName(a.Name).Name == self.GetName().Name)) ? null : self;
		GameObject managerObject = Chainloader.ManagerObject;
		if (managerObject == null)
		{
			UnityEngine.Debug.LogWarning("[Carrier Mishaps] BepInEx manager object not found; not started.");
		}
		else if (Chainloader.PluginInfos.ContainsKey("com.silvio.seapower.carriermishaps") || (UnityEngine.Object)(object)managerObject.GetComponent<Plugin>() != null)
		{
			UnityEngine.Debug.LogWarning("[Carrier Mishaps] already loaded (a copy is also in BepInEx/plugins); keep only one copy.");
		}
		else
		{
			managerObject.AddComponent<Plugin>();
		}
	}
}
