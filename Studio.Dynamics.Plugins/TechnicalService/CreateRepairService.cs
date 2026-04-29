using Microsoft.Xrm.Sdk;
using System;
using Studio.Dynamics.Plugins.classes;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Threading.Tasks;

namespace Studio.Dynamics.Plugins.TechnicalService
{
    public class CreateRepairService : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService trace = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            if (context.Depth > 1) return;
            trace.Trace("Begin Plugin Execution");

            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            Entity postImage = context.PostEntityImages.Contains("PostImage") ? context.PostEntityImages["PostImage"] : null;

            if (postImage == null)
            {
                trace.Trace("PostImage not found, plugin terminated");
                return;
            }

            string sericeSubject = postImage.GetAttributeValue<string>("subject");
            EntityReference incident_reference = postImage.GetAttributeValue<EntityReference>("regardingobjectid");
            EntityReference asset_reference = postImage.GetAttributeValue<EntityReference>("new_customerasset");
            EntityReference technician_reference = postImage.GetAttributeValue<EntityReference>("new_technician");
            OptionSetValue serviceStatuscode = postImage.GetAttributeValue<OptionSetValue>("statuscode");

            if (incident_reference == null)
            {
                trace.Trace("incident not found, can not create a new technical service");
                return;
            }

            trace.Trace($"check Status Reason: {serviceStatuscode?.Value}");
            if (serviceStatuscode != null && serviceStatuscode.Value == (int)StatusReason.RepairRequired)
            {
                Entity newtechnicalSerice = new Entity("new_technicalservice");
                newtechnicalSerice["subject"] = $"repair for {sericeSubject}";  
                newtechnicalSerice["regardingobjectid"] = incident_reference;  
                newtechnicalSerice["new_customerasset"] = asset_reference;  
                newtechnicalSerice["new_type"] = (int)TechnicalServiceType.Repair;  
                newtechnicalSerice["new_technician"] = technician_reference;  
                service.Create(newtechnicalSerice);
            }
        }
    }
}