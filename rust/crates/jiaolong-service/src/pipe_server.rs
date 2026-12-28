use crate::ServiceCoordinator;
use jiaolong_contracts::{
    CommandResult, ErrorCode, FrameCodec, FrameCodecError, HardwareCommand, HardwareMutation,
    MessageEnvelope, MessagePayload, ServiceError, PROTOCOL_VERSION,
};
use jiaolong_hardware::HardwareProvider;
use std::collections::BTreeMap;
use std::sync::Arc;
use tokio::sync::watch;
use tracing::{debug, warn};

#[cfg(windows)]
pub async fn serve_named_pipe<P: HardwareProvider + 'static>(
    pipe_name: String,
    coordinator: Arc<ServiceCoordinator<P>>,
    mut shutdown: watch::Receiver<bool>,
) -> std::io::Result<()> {
    use tokio::net::windows::named_pipe::ServerOptions;

    let mut first = true;
    loop {
        let server = ServerOptions::new()
            .first_pipe_instance(first)
            .create(&pipe_name)?;
        first = false;

        tokio::select! {
            changed = shutdown.changed() => {
                let _ = changed;
                if *shutdown.borrow() {
                    debug!("named pipe server shutting down: {pipe_name}");
                    return Ok(());
                }
            }
            conn = server.connect() => {
                match conn {
                    Ok(()) => {
                        let coord = coordinator.clone();
                        tokio::spawn(async move {
                            if let Err(err) = handle_client(server, coord).await {
                                debug!("pipe client disconnected: {err}");
                            }
                        });
                    }
                    Err(err) => {
                        warn!("pipe accept error: {err}");
                    }
                }
            }
        }
    }
}

#[cfg(windows)]
async fn handle_client<P: HardwareProvider>(
    mut stream: tokio::net::windows::named_pipe::NamedPipeServer,
    coordinator: Arc<ServiceCoordinator<P>>,
) -> Result<(), FrameCodecError> {
    while let Some(env) = FrameCodec::read_async(&mut stream).await? {
        if env.protocol_version != PROTOCOL_VERSION {
            let reply = MessageEnvelope {
                protocol_version: PROTOCOL_VERSION,
                message_id: env.message_id,
                payload: MessagePayload::Result {
                    result: CommandResult {
                        operation_id: "protocol".to_owned(),
                        state: Some(jiaolong_contracts::CommandState::Rejected),
                        mutation: Some(HardwareMutation::NoMutation),
                        error: Some(ServiceError {
                            code: ErrorCode::UnsupportedProtocol,
                            operation_id: "protocol".to_owned(),
                            is_retryable: false,
                            details: BTreeMap::new(),
                        }),
                        ..Default::default()
                    },
                },
            };
            FrameCodec::write_async(&mut stream, &reply).await?;
            continue;
        }

        if let MessagePayload::Command { command } = env.payload {
            let result = coordinator.execute(command).await;
            let reply = MessageEnvelope {
                protocol_version: PROTOCOL_VERSION,
                message_id: env.message_id,
                payload: MessagePayload::Result { result },
            };
            FrameCodec::write_async(&mut stream, &reply).await?;
        }
    }
    Ok(())
}

/// Async Named Pipe client helper used by self-tests and the upcoming desktop UI.
#[cfg(windows)]
pub async fn send_pipe_command(
    pipe_name: &str,
    message_id: impl Into<String>,
    command: HardwareCommand,
) -> Result<CommandResult, Box<dyn std::error::Error + Send + Sync>> {
    use tokio::net::windows::named_pipe::ClientOptions;

    let mut client = ClientOptions::new().open(pipe_name)?;
    let env = MessageEnvelope {
        protocol_version: PROTOCOL_VERSION,
        message_id: message_id.into(),
        payload: MessagePayload::Command { command },
    };
    FrameCodec::write_async(&mut client, &env).await?;
    let reply = FrameCodec::read_async(&mut client)
        .await?
        .ok_or("pipe closed before reply")?;
    match reply.payload {
        MessagePayload::Result { result } => Ok(result),
        _ => Err("unexpected non-result envelope from service".into()),
    }
}

#[cfg(all(test, windows))]
mod tests {
    use super::*;
    use jiaolong_contracts::{CommandState, ControlModeId, PerformanceMode};
    use jiaolong_hardware::MockHardwareProvider;
    use std::time::Duration;

    #[tokio::test]
    async fn named_pipe_round_trips_commands_end_to_end() {
        let dir = tempfile::tempdir().unwrap();
        let pipe = format!(
            r"\\.\pipe\Jiaolong.ControlCenter.Rust.UnitTest.{}",
            std::process::id()
        );
        let hw = Arc::new(MockHardwareProvider::default());
        let coord = Arc::new(ServiceCoordinator::open(hw, dir.path()));
        let (tx, rx) = watch::channel(false);

        let srv_pipe = pipe.clone();
        let srv = tokio::spawn(async move {
            let _ = serve_named_pipe(srv_pipe, coord, rx).await;
        });
        tokio::time::sleep(Duration::from_millis(40)).await;

        let ping = send_pipe_command(
            &pipe,
            "m1",
            HardwareCommand::Ping {
                operation_id: "p1".to_owned(),
            },
        )
        .await
        .unwrap();
        assert_eq!(ping.state, Some(CommandState::Applied));

        let mode = send_pipe_command(
            &pipe,
            "m2",
            HardwareCommand::SetPerformanceMode {
                operation_id: "mode-1".to_owned(),
                logical_mode: ControlModeId::Custom2,
                mode: PerformanceMode::Balanced,
            },
        )
        .await
        .unwrap();
        assert_eq!(mode.state, Some(CommandState::Applied));
        assert_eq!(mode.execution_state.unwrap().logical_mode, ControlModeId::Custom2);

        let bg = send_pipe_command(
            &pipe,
            "m3",
            HardwareCommand::GetBackgroundCatalog {
                operation_id: "bg-1".to_owned(),
            },
        )
        .await
        .unwrap();
        assert_eq!(bg.backgrounds.unwrap().len(), 9);

        let _ = tx.send(true);
        let _ = tokio::time::timeout(Duration::from_secs(1), srv).await;
    }
}
