using HNTAS.Api.Client.Model;
using HNTAS.Web.UI.Controllers;
using HNTAS.Web.UI.Helpers;
using HNTAS.Web.UI.Models;
using HNTAS.Web.UI.Models.HeatNetworkRegistration;
using HNTAS.Web.UI.Services;
using HNTAS.Web.UI.Services.Core;
using HNTAS.Web.UI.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Moq;

namespace HNTAS.Web.UI.Tests.Controllers
{
    public class ExistingHeatNetworkRegistrationControllerTests
    {
        private readonly Mock<ISessionHelper> _sessionHelperMock;
        private readonly Mock<IHeatNetworkService> _heatNetworkServiceMock;
        private readonly Mock<IOrganisationService> _organisationServiceMock;
        private readonly Mock<IAddressLookupService> _addressLookupServiceMock;
        private readonly Mock<IUserService> _userServiceMock;
        private readonly Mock<ILogger<ExistingHeatNetworkRegistrationController>> _loggerMock;

        private readonly ExistingHeatNetworkRegistrationController _controller;

        public ExistingHeatNetworkRegistrationControllerTests()
        {
            _sessionHelperMock = new Mock<ISessionHelper>();
            _heatNetworkServiceMock = new Mock<IHeatNetworkService>();
            _organisationServiceMock = new Mock<IOrganisationService>();
            _addressLookupServiceMock = new Mock<IAddressLookupService>();
            _userServiceMock = new Mock<IUserService>();
            _loggerMock = new Mock<ILogger<ExistingHeatNetworkRegistrationController>>();
            _controller = CreateController();
        }

        private ExistingHeatNetworkRegistrationController CreateController()
        {
            var controller = new ExistingHeatNetworkRegistrationController(
                _sessionHelperMock.Object,
                _heatNetworkServiceMock.Object,
                _organisationServiceMock.Object,
                _addressLookupServiceMock.Object,
                _userServiceMock.Object,
                _loggerMock.Object
            );

            var httpContext = new DefaultHttpContext();
            httpContext.Session = new MockHttpSession();

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };

            controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
            controller.Url = new Mock<IUrlHelper>().Object;

            return controller;
        }

        [Fact]
        public async Task HeatNetworkChangeCheck_Get_ReturnsView_AndSavesOfgemDetailsToSession()
        {
            var hnId = "hn-123";
            var sessionModel = new HeatNetworkChangeModel { HeatNetworkChange = "yes" };
            var heatNetworkResponse = TestingUtility.MockValid_HNService_GetAsync("HN-123");

            _controller.Url = TestingUtility.SetUpBackLink("UserManagement", "ExistingNetworks").Object;
            _heatNetworkServiceMock.Setup(x => x.GetAsync("HN-123")).ReturnsAsync(heatNetworkResponse);
            _sessionHelperMock
                .Setup(x => x.GetFromSession<HeatNetworkChangeModel>(It.IsAny<HttpContext>(), SessionKeys.HeatNetworkChangeViewModelSessionKey))
                .Returns(sessionModel);

            var result = await _controller.HeatNetworkChangeCheck(hnId);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("HeatNetworkRegistration/HeatNetworkChangeCheck", viewResult.ViewName);
            Assert.Equal(sessionModel, viewResult.Model);

            _sessionHelperMock.Verify(x => x.SaveToSession(It.IsAny<HttpContext>(), SessionKeys.HnId, "HN-123"), Times.Once);
            _sessionHelperMock.Verify(x => x.SaveToSession(It.IsAny<HttpContext>(), SessionKeys.HnName, heatNetworkResponse.Name), Times.Once);
            _sessionHelperMock.Verify(x => x.SaveToSession(
                It.IsAny<HttpContext>(),
                SessionKeys.HeatNetworkNameModelKey,
                It.Is<HeatNetworkNameModel>(m => m.HeatNetworkName == heatNetworkResponse.Name)), Times.Once);
        }

        [Fact]
        public void HeatNetworkChangeCheck_Post_InvalidModelState_ReturnsSameView()
        {
            var model = new HeatNetworkChangeModel();
            _controller.ModelState.AddModelError(nameof(HeatNetworkChangeModel.HeatNetworkChange), "Required");
            _controller.Url = TestingUtility.SetUpBackLink("UserManagement", "ExistingNetworks").Object;
            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");

            var result = _controller.HeatNetworkChangeCheck(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("HeatNetworkRegistration/HeatNetworkChangeCheck", viewResult.ViewName);
            Assert.Equal(model, viewResult.Model);

            _sessionHelperMock.Verify(x => x.SaveToSession(
                It.IsAny<HttpContext>(),
                SessionKeys.HeatNetworkChangeViewModelSessionKey,
                It.IsAny<HeatNetworkChangeModel>()), Times.Never);
        }

        [Fact]
        public void HeatNetworkChangeCheck_Post_WhenYes_RedirectsToNewAndExistingNetwork()
        {
            var model = new HeatNetworkChangeModel { HeatNetworkChange = "yes" };
            _controller.Url = TestingUtility.SetUpBackLink("UserManagement", "ExistingNetworks").Object;
            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");

            var result = _controller.HeatNetworkChangeCheck(model);

            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("HeatNetworkEcNewAndExistingNetwork", redirectResult.ActionName);

            _sessionHelperMock.Verify(x => x.SaveToSession(It.IsAny<HttpContext>(), SessionKeys.HeatNetworkChangeViewModelSessionKey, model), Times.Once);
            _sessionHelperMock.Verify(x => x.SaveToSession(
                It.IsAny<HttpContext>(),
                SessionKeys.NetworkStatusModelKey,
                It.Is<NetworkStatusModel>(m => m.BuildStatus == "NewAndExisting")), Times.Once);
        }

        [Fact]
        public void HeatNetworkChangeCheck_Post_WhenNo_RedirectsToExistingNetwork()
        {
            var model = new HeatNetworkChangeModel { HeatNetworkChange = "no" };
            _controller.Url = TestingUtility.SetUpBackLink("UserManagement", "ExistingNetworks").Object;
            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");

            var result = _controller.HeatNetworkChangeCheck(model);

            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("HeatNetworkEcExistingNetwork", redirectResult.ActionName);

            _sessionHelperMock.Verify(x => x.SaveToSession(
                It.IsAny<HttpContext>(),
                SessionKeys.NetworkStatusModelKey,
                It.Is<NetworkStatusModel>(m => m.BuildStatus == "Existing")), Times.Once);
        }

        [Fact]
        public void ExistingHeatNetworkOfgemSummary_ReturnsExpectedView()
        {
            _controller.Url = TestingUtility.SetUpBackLink("ExistingHeatNetworkRegistration", "HeatNetworkChangeCheck").Object;
            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");

            var result = _controller.ExistingHeatNetworkOfgemSummary();

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("HeatNetworkRegistration/ExistingHeatNetworkOfgemSummary", viewResult.ViewName);
        }

        [Fact]
        public void HeatNetworkEcExistingNetwork_Get_ReturnsViewWithSessionModel()
        {
            var sessionModel = new NetworkSupplyTypeModel { EnergyCentreOption = "SuppliesMultipleBuildings", MainEnergyCentreName = "EC-1" };

            _controller.Url = TestingUtility.SetUpBackLink("ExistingHeatNetworkRegistration", "HeatNetworkChangeCheck").Object;
            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");
            _sessionHelperMock
                .Setup(x => x.GetFromSession<NetworkSupplyTypeModel>(It.IsAny<HttpContext>(), SessionKeys.NetworkSupplyTypeModelKey))
                .Returns(sessionModel);

            var result = _controller.HeatNetworkEcExistingNetwork();

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("HeatNetworkRegistration/HeatNetworkEcNewOrExistingNetwork", viewResult.ViewName);
            Assert.Equal(sessionModel, viewResult.Model);
            Assert.Equal("SaveEcExistingNetwork", _controller.ViewBag.PostMethod);
        }

        [Fact]
        public void SaveEcExistingNetwork_InvalidModelState_ReturnsSameView()
        {
            var model = new NetworkSupplyTypeModel { EnergyCentreOption = "SuppliesMultipleBuildings" };

            _controller.ModelState.AddModelError(nameof(NetworkSupplyTypeModel.EnergyCentreOption), "Required");
            _controller.Url = TestingUtility.SetUpBackLink("ExistingHeatNetworkRegistration", "HeatNetworkChangeCheck").Object;
            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");

            var result = _controller.SaveEcExistingNetwork(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("HeatNetworkRegistration/HeatNetworkEcNewOrExistingNetwork", viewResult.ViewName);
            Assert.Equal(model, viewResult.Model);
        }

        [Fact]
        public void SaveEcExistingNetwork_MultipleBuildingsWithoutName_ReturnsValidationError()
        {
            var model = new NetworkSupplyTypeModel { EnergyCentreOption = "SuppliesMultipleBuildings" };

            _controller.Url = TestingUtility.SetUpBackLink("ExistingHeatNetworkRegistration", "HeatNetworkChangeCheck").Object;
            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");

            var result = _controller.SaveEcExistingNetwork(model);

            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.Equal("HeatNetworkRegistration/HeatNetworkEcNewOrExistingNetwork", viewResult.ViewName);
            Assert.True(_controller.ModelState.ContainsKey(nameof(NetworkSupplyTypeModel.MainEnergyCentreName)));
        }

        [Fact]
        public void SaveEcExistingNetwork_WhenSingleCommunalOnly_SavesConnectionSummaryAndRedirects()
        {
            var model = new NetworkSupplyTypeModel
            {
                EnergyCentreOption = NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString()
            };

            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");
            _sessionHelperMock
                .Setup(x => x.GetFromSession<NetworkSupplyTypeModel>(It.IsAny<HttpContext>(), SessionKeys.NetworkSupplyTypeModelKey))
                .Returns(model);
            _sessionHelperMock
                .Setup(x => x.GetFromSession<NetworkStatusModel>(It.IsAny<HttpContext>(), SessionKeys.NetworkStatusModelKey))
                .Returns(new NetworkStatusModel { BuildStatus = NullableOfNetworkBuildStatus.Existing.ToString() });

            var result = _controller.SaveEcExistingNetwork(model);

            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("HeatNetworkConnectionSummary", redirectResult.ActionName);

            _sessionHelperMock.Verify(x => x.SaveToSession(It.IsAny<HttpContext>(), SessionKeys.IsCommualNetworkKey, true), Times.Once);
            _sessionHelperMock.Verify(x => x.SaveToSession(It.IsAny<HttpContext>(), SessionKeys.HasOwnEnergyCentreKey, true), Times.Once);
            _sessionHelperMock.Verify(x => x.SaveToSession(
                It.IsAny<HttpContext>(),
                SessionKeys.NetworkConnectionsModelKey,
                It.Is<NetworkConnectionsViewModel>(m =>
                    m.ExistingCommunalBuildings == 1 &&
                    m.ExistingOtherDistrictNetworks == null &&
                    m.ShowExistingColumn)), Times.Once);
        }

        [Fact]
        public void SaveEcExistingNetwork_WhenMultipleBuildingsAndNewAndExisting_RedirectsToMainEcStatus()
        {
            var model = new NetworkSupplyTypeModel
            {
                EnergyCentreOption = NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString(),
                MainEnergyCentreName = "Main EC"
            };

            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");
            _sessionHelperMock
                .Setup(x => x.GetFromSession<NetworkSupplyTypeModel>(It.IsAny<HttpContext>(), SessionKeys.NetworkSupplyTypeModelKey))
                .Returns(model);
            _sessionHelperMock
                .Setup(x => x.GetFromSession<NetworkStatusModel>(It.IsAny<HttpContext>(), SessionKeys.NetworkStatusModelKey))
                .Returns(new NetworkStatusModel { BuildStatus = NetworkBuildStatus.NewAndExisting.ToString() });

            var result = _controller.SaveEcExistingNetwork(model);

            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("MainEcStatus", redirectResult.ActionName);
        }

        [Fact]
        public void SaveEcExistingNetwork_WhenSelectionChanges_ClearsDependentSessions()
        {
            var model = new NetworkSupplyTypeModel
            {
                EnergyCentreOption = NullableOfEnergyCentreType.SuppliesMultipleBuildings.ToString(),
                MainEnergyCentreName = "Main EC"
            };

            _sessionHelperMock.Setup(x => x.GetFromSession<string>(It.IsAny<HttpContext>(), SessionKeys.HnId)).Returns("HN-123");
            _sessionHelperMock
                .Setup(x => x.GetFromSession<NetworkSupplyTypeModel>(It.IsAny<HttpContext>(), SessionKeys.NetworkSupplyTypeModelKey))
                .Returns(new NetworkSupplyTypeModel { EnergyCentreOption = NullableOfEnergyCentreType.SuppliesOneCommunalBuildingOnly.ToString() });
            _sessionHelperMock
                .Setup(x => x.GetFromSession<NetworkStatusModel>(It.IsAny<HttpContext>(), SessionKeys.NetworkStatusModelKey))
                .Returns(new NetworkStatusModel { BuildStatus = NullableOfNetworkBuildStatus.Existing.ToString() });

            var result = _controller.SaveEcExistingNetwork(model);

            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("HeatNetworkConnections", redirectResult.ActionName);

            _sessionHelperMock.Verify(x => x.ClearFromSession(It.IsAny<HttpContext>(), SessionKeys.NetworkConnectionsModelKey), Times.Once);
            _sessionHelperMock.Verify(x => x.ClearFromSession(It.IsAny<HttpContext>(), SessionKeys.CommunalBuildingResponsibilityModelKey), Times.Once);
            _sessionHelperMock.Verify(x => x.ClearFromSession(It.IsAny<HttpContext>(), SessionKeys.DistrictNetworksResponsibilityModelKey), Times.Once);
            _sessionHelperMock.Verify(x => x.ClearFromSession(It.IsAny<HttpContext>(), SessionKeys.MainEnergyCentreStatusModelKey), Times.Once);
        }
    }
}
