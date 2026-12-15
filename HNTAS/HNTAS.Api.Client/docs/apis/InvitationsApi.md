# HNTAS.Api.Client.Api.InvitationsApi

All URIs are relative to *https://localhost:7117*

| Method | HTTP request | Description |
|--------|--------------|-------------|
| [**ApiInvitationsAcceptInvitationPatch**](InvitationsApi.md#apiinvitationsacceptinvitationpatch) | **PATCH** /api/Invitations/accept-invitation |  |
| [**ApiInvitationsIdAddUserInvitationPost**](InvitationsApi.md#apiinvitationsidadduserinvitationpost) | **POST** /api/Invitations/{id}/add-user-invitation |  |
| [**ApiInvitationsIdGet**](InvitationsApi.md#apiinvitationsidget) | **GET** /api/Invitations/{id} |  |
| [**ApiInvitationsInvitationIdRejectPost**](InvitationsApi.md#apiinvitationsinvitationidrejectpost) | **POST** /api/Invitations/{invitationId}/Reject |  |
| [**ApiInvitationsInvitationIdSendEmailPost**](InvitationsApi.md#apiinvitationsinvitationidsendemailpost) | **POST** /api/Invitations/{invitationId}/send-email |  |
| [**ApiInvitationsOrganisationsOrganisationIdUsersGet**](InvitationsApi.md#apiinvitationsorganisationsorganisationidusersget) | **GET** /api/Invitations/organisations/{organisationId}/users |  |
| [**ApiInvitationsUserInvitationsGet**](InvitationsApi.md#apiinvitationsuserinvitationsget) | **GET** /api/Invitations/user-invitations |  |

<a id="apiinvitationsacceptinvitationpatch"></a>
# **ApiInvitationsAcceptInvitationPatch**
> string ApiInvitationsAcceptInvitationPatch (InvitedUserRequest invitedUserRequest)




### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **invitedUserRequest** | [**InvitedUserRequest**](InvitedUserRequest.md) |  |  |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

 - **Content-Type**: application/json, application/*+json
 - **Accept**: application/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |
| **201** | Created |  -  |
| **409** | Conflict |  -  |
| **404** | Not Found |  -  |
| **500** | Internal Server Error |  -  |

[[Back to top]](#) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to Model list]](../../README.md#documentation-for-models) [[Back to README]](../../README.md)

<a id="apiinvitationsidadduserinvitationpost"></a>
# **ApiInvitationsIdAddUserInvitationPost**
> string ApiInvitationsIdAddUserInvitationPost (string id, AddInvitationRequest addInvitationRequest)




### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **id** | **string** |  |  |
| **addInvitationRequest** | [**AddInvitationRequest**](AddInvitationRequest.md) |  |  |

### Return type

**string**

### Authorization

[Bearer](../README.md#Bearer)

### HTTP request headers

 - **Content-Type**: application/json, application/*+json
 - **Accept**: text/plain, application/json, text/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **201** | Created |  -  |
| **404** | Not Found |  -  |
| **400** | Bad Request |  -  |
| **500** | Internal Server Error |  -  |

[[Back to top]](#) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to Model list]](../../README.md#documentation-for-models) [[Back to README]](../../README.md)

<a id="apiinvitationsidget"></a>
# **ApiInvitationsIdGet**
> InvitedUserResponse ApiInvitationsIdGet (string id)




### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **id** | **string** |  |  |

### Return type

[**InvitedUserResponse**](InvitedUserResponse.md)

### Authorization

No authorization required

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: text/plain, application/json, text/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |
| **404** | Not Found |  -  |
| **500** | Internal Server Error |  -  |

[[Back to top]](#) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to Model list]](../../README.md#documentation-for-models) [[Back to README]](../../README.md)

<a id="apiinvitationsinvitationidrejectpost"></a>
# **ApiInvitationsInvitationIdRejectPost**
> void ApiInvitationsInvitationIdRejectPost (string invitationId)




### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **invitationId** | **string** |  |  |

### Return type

void (empty response body)

### Authorization

No authorization required

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: text/plain, application/json, text/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **204** | No Content |  -  |
| **404** | Not Found |  -  |
| **400** | Bad Request |  -  |

[[Back to top]](#) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to Model list]](../../README.md#documentation-for-models) [[Back to README]](../../README.md)

<a id="apiinvitationsinvitationidsendemailpost"></a>
# **ApiInvitationsInvitationIdSendEmailPost**
> void ApiInvitationsInvitationIdSendEmailPost (string invitationId, SendInvitationEmailRequest sendInvitationEmailRequest)




### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **invitationId** | **string** |  |  |
| **sendInvitationEmailRequest** | [**SendInvitationEmailRequest**](SendInvitationEmailRequest.md) |  |  |

### Return type

void (empty response body)

### Authorization

[Bearer](../README.md#Bearer)

### HTTP request headers

 - **Content-Type**: application/json, application/*+json
 - **Accept**: text/plain, application/json, text/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **204** | No Content |  -  |
| **404** | Not Found |  -  |
| **500** | Internal Server Error |  -  |

[[Back to top]](#) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to Model list]](../../README.md#documentation-for-models) [[Back to README]](../../README.md)

<a id="apiinvitationsorganisationsorganisationidusersget"></a>
# **ApiInvitationsOrganisationsOrganisationIdUsersGet**
> PagedResultOfGroupedUserResult ApiInvitationsOrganisationsOrganisationIdUsersGet (string organisationId, List<string> roles = null, int pageNumber = null, int pageSize = null, string sortBy = null, string sortDirection = null)




### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **organisationId** | **string** |  |  |
| **roles** | [**List&lt;string&gt;**](string.md) |  | [optional]  |
| **pageNumber** | **int** |  | [optional] [default to 1] |
| **pageSize** | **int** |  | [optional] [default to 20] |
| **sortBy** | **string** |  | [optional] [default to &quot;name&quot;] |
| **sortDirection** | **string** |  | [optional] [default to &quot;asc&quot;] |

### Return type

[**PagedResultOfGroupedUserResult**](PagedResultOfGroupedUserResult.md)

### Authorization

[Bearer](../README.md#Bearer)

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: text/plain, application/json, text/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to Model list]](../../README.md#documentation-for-models) [[Back to README]](../../README.md)

<a id="apiinvitationsuserinvitationsget"></a>
# **ApiInvitationsUserInvitationsGet**
> List&lt;Invitation&gt; ApiInvitationsUserInvitationsGet (string invitedEmail = null, string invitedOrgId = null)




### Parameters

| Name | Type | Description | Notes |
|------|------|-------------|-------|
| **invitedEmail** | **string** |  | [optional]  |
| **invitedOrgId** | **string** |  | [optional]  |

### Return type

[**List&lt;Invitation&gt;**](Invitation.md)

### Authorization

No authorization required

### HTTP request headers

 - **Content-Type**: Not defined
 - **Accept**: text/plain, application/json, text/json


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |
| **404** | Not Found |  -  |

[[Back to top]](#) [[Back to API list]](../../README.md#documentation-for-api-endpoints) [[Back to Model list]](../../README.md#documentation-for-models) [[Back to README]](../../README.md)

