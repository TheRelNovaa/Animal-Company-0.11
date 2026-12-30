using System;
using UnityEngine;

[Serializable]
public struct PIDState
{
	public PIDSettings pidSettings;

	public Vector3 errorIntegration;

	private Vector3 lastPosition;

	public Vector3 lastError;

	private bool derivateInitialized;

	public Vector3 UpdateCommand(Vector3 error, float dt, bool ignoreIntegration = false)
	{
		Vector3 integral = Vector3.zero;
		if (!ignoreIntegration)
		{
			errorIntegration += error * dt;
			errorIntegration = Vector3.ClampMagnitude(errorIntegration, pidSettings.maxIntegrationMagnitude);
			integral = errorIntegration * pidSettings.integralGain;
		}
		Vector3 derivative = derivateInitialized ? (error - lastError) / dt * pidSettings.derivativeGain : Vector3.zero;
		lastError = error;
		derivateInitialized = true;
		return error * pidSettings.proportionalGain + integral + derivative;
	}

	public void Reset()
	{
		Debug.LogError("Reset");
		derivateInitialized = false;
		lastError = Vector3.zero;
		errorIntegration = Vector3.zero;
	}
}
