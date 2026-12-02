# HNTAS.Api.Client.Api.ImportApi

All URIs are relative to *https://localhost:7117*

| Method | HTTP request | Description |
|--------|--------------|-------------|
| [**ApiImportUploadCsvPost**](ImportApi.md#apiimportuploadcsvpost) | **POST** /api/Import/upload-csv |  |

<a id="apiimportuploadcsvpost"></a>
# **ApiImportUploadCsvPost**
> ImportResult ApiImportUploadCsvPost (List<OfgemImportData> ofgemImportData)




### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **ofgemImportData** | [**List&lt;OfgemImportData&gt;**](OfgemImportData.md) |  |  |

### Return type

[**ImportResult**](ImportResult.md)

### Authorization

[Bearer](../README.md#Bearer)

### HTTP request headers

 - **Content-Type**: application/json, application/*+json
 - **Accept**: text/plain, application/json, text/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |
| **500** | Internal Server Error |  -  |
| **499** | Client Closed Request |  -  |

[[Back to top]](#) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to Model list]](../../README.md#documentation-for-models) [[Back to README]](../../README.md)

