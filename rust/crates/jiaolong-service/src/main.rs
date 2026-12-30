use jiaolong_contracts::{
    CommandState, ControlModeId, FanControlMode, FanPlan, HardwareCommand, PerformanceMode,
    TurboBranchTier, DEFAULT_RUST_PIPE_NAME,
};
use jiaolong_hardware::{MockHardwareProvider, WindowsReadOnlyTelemetryReader};
use jiaolong_service::{send_pipe_command, serve_named_pipe, ServiceCoordinator};
use std::path::PathBuf;
use std::sync::Arc;
use std::time::Duration;
use tokio::sync::watch;

#[tokio::main]
async fn main() {
    tracing_subscriber::fmt()
        .with_env_filter(
            tracing_subscriber::EnvFilter::try_from_default_env()
                .unwrap_or_else(|_| tracing_subscriber::EnvFilter::new("info")),
        )
        .init();

    let args: Vec<String> = std::env::args().collect();
    if args.iter().any(|a| a == "--readonly-probe") {
        let reader = WindowsReadOnlyTelemetryReader::new(true);
        match reader.read_snapshot() {
            Ok(snap) => {
                println!("{}", serde_json::to_string_pretty(&snap).unwrap());
                std::process::exit(0);
            }
            Err(err) => {
                eprintln!("readonly-probe failed: {err}");
                std::process::exit(1);
            }
        }
    }

    if args.iter().any(|a| a == "--self-test") {
        if let Err(err) = run_self_test().await {
            eprintln!("self-test failed: {err}");
            std::process::exit(1);
        }
        return;
    }

    let pipe_name = flag_value(&args, "--pipe").unwrap_or_else(|| DEFAULT_RUST_PIPE_NAME.to_owned());
    let data_dir = flag_value(&args, "--data-dir")
        .map(PathBuf::from)
        .unwrap_or_else(|| std::env::temp_dir().join("XisuraRustDev"));

    tracing::info!("starting jiaolong-service (Rust) on {pipe_name}, data={}", data_dir.display());
    let provider = Arc::new(MockHardwareProvider::default());
    let coordinator = Arc::new(ServiceCoordinator::open(provider, data_dir));
    let (_tx, rx) = watch::channel(false);
    if let Err(err) = serve_named_pipe(pipe_name, coordinator, rx).await {
        eprintln!("named pipe server error: {err}");
        std::process::exit(1);
    }
}

fn flag_value(args: &[String], flag: &str) -> Option<String> {
    args.windows(2).find(|w| w[0] == flag).map(|w| w[1].clone())
}

async fn run_self_test() -> Result<(), Box<dyn std::error::Error + Send + Sync>> {
    let pipe = format!(
        r"\\.\pipe\Jiaolong.ControlCenter.Rust.SelfTest.{}",
        std::process::id()
    );
    let data_dir = std::env::temp_dir().join(format!("xisura-rust-selftest-{}", std::process::id()));
    let provider = Arc::new(MockHardwareProvider::default());
    let coord = Arc::new(ServiceCoordinator::open(provider, &data_dir));
    let (tx, rx) = watch::channel(false);

    let srv_pipe = pipe.clone();
    let srv = tokio::spawn(async move {
        let _ = serve_named_pipe(srv_pipe, coord, rx).await;
    });
    tokio::time::sleep(Duration::from_millis(50)).await;

    let ping = send_pipe_command(&pipe, "1", HardwareCommand::Ping { operation_id: "p1".into() }).await?;
    assert_eq!(ping.state, Some(CommandState::Applied));

    let tel = send_pipe_command(&pipe, "2", HardwareCommand::GetTelemetry { operation_id: "t1".into() }).await?;
    assert!(tel.telemetry.is_some());

    let c1 = send_pipe_command(&pipe, "3", HardwareCommand::SetPerformanceMode {
        operation_id: "c1".into(),
        logical_mode: ControlModeId::Custom1,
        mode: PerformanceMode::Quiet,
    }).await?;
    assert_eq!(c1.state, Some(CommandState::Applied));

    let tq = send_pipe_command(&pipe, "4", HardwareCommand::ApplyTurboBranch {
        operation_id: "tq".into(),
        tier: TurboBranchTier::Extreme,
    }).await?;
    assert_eq!(tq.state, Some(CommandState::Applied));

    let sc = send_pipe_command(&pipe, "5", HardwareCommand::SetStrongCooling {
        operation_id: "sc".into(),
        enabled: true,
    }).await?;
    assert_eq!(sc.execution_state.unwrap().strong_cooling_active, true);

    let fan = send_pipe_command(&pipe, "6", HardwareCommand::ApplyFanPlan {
        operation_id: "fan".into(),
        plan: FanPlan {
            mode: FanControlMode::Curve,
            fixed_duty_percent: 60,
            max_rpm: None,
            fixed_rpm: None,
            cpu_curve: FanPlan::recommended_curve(4),
            gpu_curve: FanPlan::recommended_curve(4),
        },
    }).await?;
    assert_eq!(fan.state, Some(CommandState::Applied));

    let bg = send_pipe_command(&pipe, "7", HardwareCommand::GetBackgroundCatalog {
        operation_id: "bg".into(),
    }).await?;
    assert_eq!(bg.backgrounds.unwrap().len(), 9);

    let _ = tx.send(true);
    let _ = tokio::time::timeout(Duration::from_secs(1), srv).await;
    let _ = std::fs::remove_dir_all(&data_dir);

    println!("SELF_TEST_OK pipe={pipe} checks=7/7");
    Ok(())
}
