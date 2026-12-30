using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.API;
using Oculus.Platform;
using Oculus.Platform.Models;
using SpatialSys.CommandLib;
using UnityEngine;

namespace AnimalCompany
{
	public class ProductsManager : MonoBehaviour
	{
		public class FetchProductsCommand : CustomCoroutineCommand
		{
			public override IEnumerator<Command> ExecuteAsync()
			{
				int delay = 50;
				while (!hasFinalized)
				{
					TaskCommand<ApiProduct[]> getProductsCmd = Commands.Task(token => App.api.GetProductsAsync(App.apiSession, token));
					yield return getProductsCmd;
					if (getProductsCmd.result != null && getProductsCmd.result.Length != 0)
					{
						App.ExecuteAction(new UpdateProductsAction(getProductsCmd.result));
						break;
					}
					delay += 10;
					yield return Commands.WaitForSeconds(delay);
				}
				if (UnityEngine.Application.isEditor)
				{
					yield break;
				}
				bool fetchProductsCompleted = false;
				string[] skuList = App.state.products.all.Values.Select(p => p.id.value).ToArray();
				ProductList metaQuestProducts = null;
				IAP.GetProductsBySKU(skuList).OnComplete(result =>
				{
					if (!result.IsError)
					{
						metaQuestProducts = result.Data;
						Log.Info(LogChannel.IAP, string.Format("Fetched {0} products by SKU", metaQuestProducts.Count));
						foreach (Product product in metaQuestProducts)
						{
							Log.Info(LogChannel.IAP, "Product: " + product.Name + " (" + product.FormattedPrice + ")");
						}
					}
					else
					{
						Log.Error(LogChannel.IAP, string.Format("Failed to fetch products by SKU; isError={0} msgType={1}", result.IsError, result.Type), new Dictionary<string, object>
						{
							{ "skuList", skuList },
							{ "errorCode", result.GetError()?.Code },
							{ "errorHttpCode", result.GetError()?.HttpCode },
							{ "errorMessage", result.GetError()?.Message }
						});
						Cancel();
					}
					fetchProductsCompleted = true;
				});
				while (!fetchProductsCompleted)
				{
					yield return null;
				}
				App.ExecuteAction(new UpdateMetaQuestAddOnsAction(metaQuestProducts));
			}
		}

		private CommandHandle _fetchProductsCommandHandle = CommandHandle.Default;

		private void Awake()
		{
			_fetchProductsCommandHandle = App.ScheduleCommand(new FetchProductsCommand());
		}

		private void OnDestroy()
		{
			_fetchProductsCommandHandle.Cancel();
		}
	}
}
