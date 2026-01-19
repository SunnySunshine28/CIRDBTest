using Quartz;
using Quartz.Impl;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIRDB;

public class SchedulerService
{
    private IScheduler _scheduler;
    private readonly UpdateService _updateService;

    public SchedulerService(UpdateService updateService)
    {
        _updateService = updateService;
    }

    public async Task StartAsync()
    {
        // Конфигурация планировщика (in-memory)
        var props = new NameValueCollection
        {
            { "quartz.serializer.type", "binary" },
            { "quartz.jobStore.type", "Quartz.Simpl.RAMJobStore, Quartz" },
            { "quartz.threadPool.threadCount", "1" }
        };

        var factory = new StdSchedulerFactory(props);
        _scheduler = await factory.GetScheduler();
        await _scheduler.Start();

        // Создаем JobDataMap с сервисом обновлений
        var jobData = new JobDataMap
        {
            ["UpdateService"] = _updateService
        };

        var job = JobBuilder.Create<UpdateCheckJob>()
            .UsingJobData(jobData) // Правильная передача данных
            .Build();

        var trigger = TriggerBuilder.Create()
            .StartNow()
            .WithSimpleSchedule(x => x
                .WithInterval(TimeSpan.FromHours(24))
                .RepeatForever())
            .Build();

        await _scheduler.ScheduleJob(job, trigger);
    }

    public async Task StopAsync()
    {
        if (_scheduler != null && !_scheduler.IsShutdown)
        {
            await _scheduler.Shutdown();
        }
    }
}

[DisallowConcurrentExecution]
public class UpdateCheckJob : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var jobData = context.MergedJobDataMap;
        var updateService = jobData["UpdateService"] as UpdateService;

        if (updateService != null)
        {
            if (await updateService.CheckForUpdatesAsync())
            {
                await updateService.DownloadUpdateAsync();
            }
        }
    }
}
