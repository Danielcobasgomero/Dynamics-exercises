using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Studio.Dynamics.Plugins.classes;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IdentityModel.Metadata;
using System.Linq;
using System.Runtime.Remoting.Contexts;
using System.Runtime.Remoting.Services;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Studio.Dynamics.Plugins.TechnicalService
{
    /// <summary>
    /// Plugin per convalidare che non esistano altri Technical Service 
    /// in stato 'Pre-Operation' legati allo stesso Case prima della creazione.
    /// </summary>
    /// 
    public class PreventDuplicateActiveIntervention : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            if (serviceProvider == null)
            {
                throw HelpException("serviceProvider null");
            }

            ITracingService trace = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            trace.Trace("Begin Plugin Execution");

            try
            {
                IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
                IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

                trace.Trace($"record ID: {context.PrimaryEntityId}");
                Entity currentTarget = context.InputParameters.Contains("Target") ? (Entity)context.InputParameters["Target"] : null;
                Entity preImage = context.PreEntityImages.Contains("PreImage") ? context.PreEntityImages["PreImage"] : null;

                EntityReference incident_reference = null;
                EntityCollection technicalServices = new EntityCollection();
                OptionSetValue status = null;

                object[] activeStates = {
                    (int)TechnicalServiceState.Open,
                    (int)TechnicalServiceState.Scheduled
                };


                trace.Trace("get currentTarget incident_reference");
                if (currentTarget != null)
                {
                    incident_reference = currentTarget.GetAttributeValue<EntityReference>("regardingobjectid");
                }

                trace.Trace($"get preImage incident_reference");
                if(incident_reference == null && preImage != null)
                {
                    incident_reference = preImage.GetAttributeValue<EntityReference>("regardingobjectid");
                }
                 
                trace.Trace($"get status");
                status = currentTarget?.GetAttributeValue<OptionSetValue>("statecode") ?? preImage?.GetAttributeValue<OptionSetValue>("statecode");

                trace.Trace($"check status");
                if (status == null || !activeStates.Cast<int>().Contains(status.Value))
                {
                    return;
                };

                trace.Trace($"check incident");
                if (incident_reference != null)
                {
                    trace.Trace($"incident reference: {incident_reference.Id}");
                    technicalServices = GetTechnicalService(incident_reference.Id, activeStates, context.PrimaryEntityId, service);

                    if (technicalServices.Entities.Count > 0)
                    {
                        trace.Trace($"number of services found: {technicalServices.Entities.Count}");
                        throw HelpException(MessageBuilder(technicalServices.Entities.Count));
                    }
                }
            }
            catch (Exception ex)
            {
                trace.Trace("An exception occurred: {0}", ex.ToString());
                throw;
            }
        }
        private EntityCollection GetTechnicalService(Guid incidentId, Object[] activeStates, Guid recordId, IOrganizationService service)
        {
            QueryExpression query = new QueryExpression("new_technicalservice");
            query.NoLock = true;
            query.ColumnSet = new ColumnSet("statecode");
            query.Criteria.AddCondition("regardingobjectid", ConditionOperator.Equal, incidentId);
            if (recordId != Guid.Empty)
            {
                query.Criteria.AddCondition("activityid", ConditionOperator.NotEqual, recordId);
            }
            query.Criteria.AddCondition("statecode", ConditionOperator.In, activeStates);
            return service.RetrieveMultiple(query);
        }
        private string MessageBuilder(int serviceCounter)
        {
            string message;
            if (serviceCounter > 1)
            {
                message = $"Attenzione: Esistono già {serviceCounter} servizi aperti su questo caso";
            }
            else
            {
                message = $"Attenzione: Esiste già un intervento aperto per questo Caso";
            }

            return message;
        }
        private InvalidPluginExecutionException HelpException( string message)
        {
            return new InvalidPluginExecutionException(message);
        }
    }
}
