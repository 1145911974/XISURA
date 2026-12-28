use crate::mi_protocol::BOARD_MRID6_23;
use crate::HardwareError;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum AccessPolicy {
    ReadOnlySafe,
    WritableVerified,
}

/// Hardware safety gate ensuring writes only occur on verified boards with no conflict flags.
#[derive(Debug, Clone)]
pub struct HardwareWriteGate {
    policy: AccessPolicy,
    board_product: String,
    third_party_conflict: bool,
}

impl HardwareWriteGate {
    pub fn new(policy: AccessPolicy, board_product: impl Into<String>) -> Self {
        Self {
            policy,
            board_product: board_product.into(),
            third_party_conflict: false,
        }
    }

    pub fn set_conflict(&mut self, conflict: bool) {
        self.third_party_conflict = conflict;
    }

    pub fn check_write(&self) -> Result<(), HardwareError> {
        if self.policy != AccessPolicy::WritableVerified {
            return Err(HardwareError::WriteBlocked("read-only safe mode".to_owned()));
        }
        if !self.board_product.eq_ignore_ascii_case(BOARD_MRID6_23) {
            return Err(HardwareError::WriteBlocked(format!(
                "unsupported board '{}', expected '{BOARD_MRID6_23}'",
                self.board_product
            )));
        }
        if self.third_party_conflict {
            return Err(HardwareError::WriteBlocked(
                "conflicting third-party controller active".to_owned(),
            ));
        }
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn write_gate_enforces_policy_board_and_conflict() {
        let ro = HardwareWriteGate::new(AccessPolicy::ReadOnlySafe, "MRID6-23");
        assert!(ro.check_write().is_err());

        let bad_board = HardwareWriteGate::new(AccessPolicy::WritableVerified, "OTHER");
        assert!(bad_board.check_write().is_err());

        let mut ok = HardwareWriteGate::new(AccessPolicy::WritableVerified, "MRID6-23");
        assert!(ok.check_write().is_ok());
        ok.set_conflict(true);
        assert!(ok.check_write().is_err());
    }
}
